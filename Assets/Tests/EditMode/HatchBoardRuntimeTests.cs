// @trace DR-106 DR-109 DR-110 DR-111 DR-112 DR-113 FR-14-01 FR-14-02 FR-14-03 FR-14-04 FR-14-05 FR-14-06 FR-14-07 SYS-05
namespace ZombieDoomsday.EditModeTests
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Boards;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Map;

    public sealed class HatchBoardRuntimeTests
    {
        private EconomyWallet wallet;
        private RewardService rewards;
        private List<(int Boards, int Max)> events;
        private HatchBoardRuntime runtime;

        private static HatchDefinition Definition(int maxBoards = 6, float tear = 2f, float repair = 1f, int reward = 10)
        {
            return new HatchDefinition(
                "hatch_a_1",
                "",
                new Vector2Int(3, 10),
                new Vector2(-14.5f, 2f),
                new Vector2(-14.3f, 2f),
                maxBoards,
                tear,
                repair,
                reward,
                1.7f);
        }

        [SetUp]
        public void SetUp()
        {
            wallet = new EconomyWallet();
            rewards = new RewardService(wallet);
            events = new List<(int, int)>();
            runtime = new HatchBoardRuntime(Definition(), rewards, (boards, max) => events.Add((boards, max)));
        }

        [Test]
        public void StartsFull_WithNoBoardsChangedEvents()
        {
            Assert.AreEqual(6, runtime.Boards);
            Assert.AreEqual(6, runtime.MaxBoards);
            Assert.IsTrue(runtime.IsFull);
            Assert.IsFalse(runtime.IsOpen);
            Assert.AreEqual(0, events.Count);
        }

        [Test]
        public void Tear_RemovesOnePlank_PerThreshold_AndRaisesEvent()
        {
            Assert.IsFalse(runtime.AddTear(1f));
            Assert.AreEqual(6, runtime.Boards);

            Assert.IsTrue(runtime.AddTear(1f));
            Assert.AreEqual(5, runtime.Boards);
            Assert.AreEqual(1, events.Count);
            Assert.AreEqual((5, 6), events[0]);
        }

        [Test]
        public void MultipleZombies_AccelerateTearing()
        {
            Assert.IsFalse(runtime.AddTear(1f), "zombie A reaches half of the plank progress");
            Assert.IsTrue(runtime.AddTear(1f), "zombie B completes the same plank");
            Assert.AreEqual(5, runtime.Boards);
        }

        [Test]
        public void Tear_WithZombieConfiguredSecondsPerPlank_UsesThatTime()
        {
            Assert.IsFalse(runtime.AddTear(0.5f, 1f), "fast zombie needs 1s per plank: 0.5s is half");
            Assert.IsTrue(runtime.AddTear(0.5f, 1f), "second 0.5s finishes the plank");
            Assert.AreEqual(5, runtime.Boards);
        }

        [Test]
        public void Tear_DifferentZombieKinds_StackByPlankFraction()
        {
            // Slow zombie: 4s per plank -> 1s adds 0.25 plank. Fast zombie: 1s per plank -> 0.25s adds 0.25.
            Assert.IsFalse(runtime.AddTear(1f, 4f));
            Assert.IsFalse(runtime.AddTear(0.25f, 1f));
            Assert.AreEqual(6, runtime.Boards, "0.5 plank total is not enough");
            Assert.IsTrue(runtime.AddTear(0.5f, 1f), "another 0.5 plank completes the board");
            Assert.AreEqual(5, runtime.Boards);
        }

        [Test]
        public void Tear_NonPositiveSecondsPerPlank_IsIgnored()
        {
            Assert.IsFalse(runtime.AddTear(10f, 0f));
            Assert.IsFalse(runtime.AddTear(10f, -1f));
            Assert.AreEqual(6, runtime.Boards);
        }

        [Test]
        public void TearToZero_OpensHatch_AndNeverGoesNegative()
        {
            for (int i = 0; i < 6; i++)
            {
                Assert.IsTrue(runtime.AddTear(2f));
            }

            Assert.AreEqual(0, runtime.Boards);
            Assert.IsTrue(runtime.IsOpen);
            Assert.IsFalse(runtime.AddTear(10f), "open hatch ignores more tearing");
            Assert.AreEqual(0, runtime.Boards);
        }

        [Test]
        public void Repair_OnFullBoards_IsRefused_NoReward_NoProgress()
        {
            Assert.IsFalse(runtime.RepairTick(5f));
            Assert.IsTrue(runtime.IsFull);
            Assert.AreEqual(0f, runtime.RepairProgress01, 0.0001f);
            Assert.AreEqual(0, wallet.Score);
            Assert.AreEqual(0, events.Count);
        }

        [Test]
        public void RepairTick_CompletesPlank_GrantsEqualScoreAndGold_MarksBoardChanged()
        {
            runtime.AddTear(2f); // boards 5
            Assert.AreEqual(5, runtime.Boards);

            Assert.IsFalse(runtime.RepairTick(0.5f));
            Assert.AreEqual(0.5f, runtime.RepairProgress01, 0.0001f);
            Assert.AreEqual(5, runtime.Boards);

            Assert.IsTrue(runtime.RepairTick(0.5f));
            Assert.AreEqual(6, runtime.Boards);
            Assert.AreEqual(10, wallet.Score, "repair reward adds score");
            Assert.AreEqual(10, wallet.Gold, "repair reward adds the same amount of gold");
            Assert.IsTrue(rewards.HasGranted("board:hatch_a_1:1"));
            Assert.AreEqual((6, 6), events[events.Count - 1]);
        }

        [Test]
        public void EachCompletedPlank_HasUniqueRewardKey()
        {
            runtime.AddTear(2f);
            runtime.AddTear(2f); // boards 4
            runtime.RepairTick(1f); // boards 5, seq 1
            runtime.RepairTick(1f); // boards 6, seq 2

            Assert.IsTrue(rewards.HasGranted("board:hatch_a_1:1"));
            Assert.IsTrue(rewards.HasGranted("board:hatch_a_1:2"));
            Assert.AreEqual(20, wallet.Score);
            Assert.AreEqual(20, wallet.Gold);
        }

        [Test]
        public void CancelRepair_ResetsProgress()
        {
            runtime.AddTear(2f);
            Assert.IsFalse(runtime.RepairTick(0.6f));
            runtime.CancelRepair();
            Assert.AreEqual(0f, runtime.RepairProgress01, 0.0001f);

            Assert.IsFalse(runtime.RepairTick(0.6f), "progress restarted from zero after interrupt");
            Assert.AreEqual(5, runtime.Boards);
            Assert.AreEqual(0, wallet.Score);
        }

        [Test]
        public void Reset_RestoresFullBoards_AndAnnounces()
        {
            for (int i = 0; i < 6; i++)
            {
                runtime.AddTear(2f);
            }

            runtime.Reset();

            Assert.AreEqual(6, runtime.Boards);
            Assert.IsTrue(runtime.IsFull);
            Assert.AreEqual((6, 6), events[events.Count - 1]);
        }

        [Test]
        public void RepairProgress01_ClampsAndZeroDeltaIsIgnored()
        {
            runtime.AddTear(2f);
            runtime.RepairTick(0.25f);
            Assert.AreEqual(0.25f, runtime.RepairProgress01, 0.0001f);
            Assert.IsFalse(runtime.RepairTick(0f));
            Assert.AreEqual(0.25f, runtime.RepairProgress01, 0.0001f);
        }
    }
}
