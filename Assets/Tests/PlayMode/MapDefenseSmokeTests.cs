// @trace DR-98 DR-99 DR-106 DR-107 DR-108 DR-113 DR-119 AC-B4-01 AC-B4-02 AC-B4-13
namespace ZombieDoomsday.PlayModeTests
{
    using System.Collections;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Rounds;
    using ZombieDoomsday.Session;

    public sealed class MapDefenseSmokeTests
    {
        private const string SceneName = "Combat";

        private static bool CombatSceneInBuildSettings()
        {
#if UNITY_EDITOR
            foreach (var scene in UnityEditor.EditorBuildSettings.scenes)
            {
                if (scene.path != null && scene.path.EndsWith("Combat.unity"))
                {
                    return true;
                }
            }

            return false;
#else
            return false;
#endif
        }

        [UnityTest]
        public IEnumerator MapDefense_InitialState_ZombieTearsOutside_RestartResets()
        {
            if (!CombatSceneInBuildSettings())
            {
                Assert.Ignore("Combat scene not generated yet; run menu ZombieDoomsday/Combat/Generate Combat Scene And Configs first");
            }

            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;

            var root = CompositionRoot.Instance;
            Assert.IsNotNull(root, "composition root must exist in Combat scene");
            var director = CombatDirector.Instance;
            Assert.IsNotNull(director, "CombatDirector must exist in Combat scene");
            Assert.AreEqual(SessionPhase.Running, root.Session.CurrentPhase);

            // Door starts locked: hatches bound to it are locked, hatches without a door are available.
            Assert.IsFalse(director.IsDoorOpen("door_a_b"), "door starts closed");
            Assert.IsFalse(director.IsHatchUnlocked("hatch_b_1"), "hatch b_1 waits for its door");
            Assert.IsFalse(director.IsHatchUnlocked("hatch_b_2"), "hatch b_2 waits for its door");
            Assert.IsTrue(director.IsHatchUnlocked("hatch_a_1"), "hatch a_1 is available from round 1");
            Assert.IsTrue(director.IsHatchUnlocked("hatch_a_2"), "hatch a_2 is available from round 1");

            // All four hatches start with full boards.
            Assert.AreEqual(6, director.GetHatchBoards("hatch_a_1"));
            Assert.AreEqual(6, director.GetHatchBoards("hatch_a_2"));
            Assert.AreEqual(6, director.GetHatchBoards("hatch_b_1"));
            Assert.AreEqual(6, director.GetHatchBoards("hatch_b_2"));

            // Intermission waits for the Tab prompt; eligible hatches are snapshotted at round start.
            Assert.AreEqual(RoundPhase.Intermission, director.RoundPhaseState, "round 1 starts in intermission");
            Assert.AreEqual(0, director.EligibleHatches.Count, "no eligible hatches before the round starts");
            Assert.IsTrue(director.RequestStartNextRound(), "start round 1");
            yield return null;

            Assert.AreEqual(RoundPhase.Combat, director.RoundPhaseState, "round 1 should enter combat after the start request");
            Assert.AreEqual(2, director.EligibleHatches.Count, "only unlocked hatches are eligible");
            Assert.AreEqual("hatch_a_1", director.EligibleHatches[0].Id);
            Assert.AreEqual("hatch_a_2", director.EligibleHatches[1].Id);

            float deadline = Time.realtimeSinceStartup + 10f;
            while (director.ActiveZombieCount == 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.Greater(director.ActiveZombieCount, 0, "expected at least one zombie spawn");
            var zombie = director.ActiveZombies[0];
            Assert.IsTrue(zombie.IsTearing, "boards are full, so the zombie must be tearing outside");
            Assert.Less(zombie.Position.x, -13.5f, "zombie spawned outside the west wall behind the boarded hatch");
            Assert.AreEqual(6, director.GetHatchBoards("hatch_a_1"), "boards are still full right after the spawn");

            // Restart resets the whole map state.
            Assert.AreEqual(SessionCommandResult.Executed, root.Session.RestartSession());
            yield return null;
            Assert.AreEqual(SessionPhase.Running, root.Session.CurrentPhase);
            Assert.IsFalse(director.IsDoorOpen("door_a_b"), "door is closed again after restart");
            Assert.IsFalse(director.IsHatchUnlocked("hatch_b_1"), "hatch b_1 is locked again after restart");
            Assert.AreEqual(0, director.ActiveZombieCount, "restart clears all zombies");
            Assert.AreEqual(1, director.RoundNumber);
            Assert.AreEqual(6, director.GetHatchBoards("hatch_a_1"), "boards are restored to max after restart");
            Assert.AreEqual(6, director.GetHatchBoards("hatch_b_2"), "boards are restored to max after restart");
        }

        [UnityTest]
        public IEnumerator UnpaidDoors_DoNotStallRoundsTwoAndThree()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;
            var director = CombatDirector.Instance;
            for (int round = 1; round <= 3; round++)
            {
                Assert.AreEqual(round, director.RoundNumber);
                Assert.IsTrue(director.RequestStartNextRound());
                Assert.AreEqual(2, director.EligibleHatches.Count);
                Assert.IsFalse(director.IsDoorOpen("door1"));
                Assert.IsFalse(director.IsDoorOpen("door2"));
                int before = director.Kills;
                float deadline = Time.realtimeSinceStartup + 30f;
                while (director.RoundPhaseState == RoundPhase.Combat && Time.realtimeSinceStartup < deadline)
                {
                    for (int i = director.ActiveZombieCount - 1; i >= 0; i--)
                    {
                        var zombie = director.ActiveZombies[i];
                        StringAssert.StartsWith("hatch_a_", zombie.HatchId);
                        zombie.ApplyHit(9999f);
                    }
                    yield return null;
                }
                Assert.Greater(director.Kills, before);
                Assert.AreEqual(RoundPhase.Intermission, director.RoundPhaseState);
            }
        }

        [UnityTest]
        public IEnumerator PaidDoor_ChargesOnce_AndLinkedHatchJoinsNextRound()
        {
            if (!CombatSceneInBuildSettings())
            {
                Assert.Ignore("Combat scene not generated yet; run menu ZombieDoomsday/Combat/Generate Combat Scene And Configs first");
            }

            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;

            var root = CompositionRoot.Instance;
            Assert.IsNotNull(root, "composition root must exist in Combat scene");
            var director = CombatDirector.Instance;
            Assert.IsNotNull(director, "CombatDirector must exist in Combat scene");

            // Check the actual scene door via the same proximity and input path used in play.
            DoorView targetDoor = null;
            DoorView[] doorViews = Object.FindObjectsOfType<DoorView>();
            for (int i = 0; i < doorViews.Length; i++)
            {
                if (doorViews[i] != null && doorViews[i].DoorId == "door1")
                {
                    targetDoor = doorViews[i];
                    break;
                }
            }

            Assert.IsNotNull(targetDoor);

            SpawnHatchView linkedHatch = null;
            SpawnHatchView[] hatchViews = Object.FindObjectsOfType<SpawnHatchView>();
            for (int i = 0; i < hatchViews.Length; i++)
            {
                if (hatchViews[i] != null && hatchViews[i].LinkedDoor == targetDoor)
                {
                    linkedHatch = hatchViews[i];
                    break;
                }
            }

            Assert.IsNotNull(linkedHatch, "the first door needs a linked hatch for this smoke test");
            string doorId = targetDoor.DoorId;
            string hatchId = linkedHatch.HatchId;

            Assert.IsFalse(director.IsDoorOpen(doorId), "door starts closed");
            Assert.IsFalse(director.IsHatchUnlocked(hatchId), "linked hatch starts locked");
            Assert.AreEqual(InteractionPromptKind.DoorInsufficientGold, targetDoor.GetPrompt().Kind);

            Assert.IsTrue(director.RequestStartNextRound(), "start round 1");
            yield return null;
            var interactions = Object.FindObjectOfType<InteractionController>();
            Vector2 near = targetDoor.Position + Vector2.left;
            director.DebugSetGold(targetDoor.Price - 1);
            Assert.IsFalse(interactions.Tick(near, true, false, 0, false).IsSuccess);
            Assert.AreEqual(targetDoor.Price - 1, director.Gold);
            Assert.IsFalse(director.IsDoorOpen(doorId));
            director.DebugSetGold(2 * targetDoor.Price);
            Assert.IsFalse(interactions.Tick(Vector2.zero, true, false, 0, false).IsSuccess);
            Assert.IsFalse(interactions.Tick(near, false, true, 0, false).IsSuccess, "holding E without a new press");
            Assert.AreEqual(InteractionPromptKind.OpenDoor, interactions.CurrentPrompt.Kind);
            Assert.AreEqual(targetDoor.Price, interactions.CurrentPrompt.Cost);
            int score = director.Score;
            Assert.IsTrue(interactions.Tick(near, true, true, 0, false).IsSuccess);
            Assert.IsTrue(director.IsDoorOpen(doorId));
            Assert.IsFalse(targetDoor.BlockingCollider.enabled);
            Assert.IsTrue(director.IsHatchUnlocked(hatchId));
            Assert.AreEqual(2, director.EligibleHatches.Count, "in-progress wave keeps its spawn snapshot");
            Assert.IsFalse(interactions.Tick(near, true, true, 0, false).IsSuccess);
            Assert.AreEqual(targetDoor.Price, director.Gold);
            Assert.AreEqual(score, director.Score);

            // Clear round 1 fast: kill every spawned zombie as soon as it appears.
            float deadline = Time.realtimeSinceStartup + 25f;
            while (!(director.RoundNumber == 2 && director.RoundPhaseState == RoundPhase.Intermission)
                && Time.realtimeSinceStartup < deadline)
            {
                var active = director.ActiveZombies;
                for (int i = active.Count - 1; i >= 0; i--)
                {
                    if (active[i] != null)
                    {
                        active[i].ApplyHit(9999f);
                    }
                }

                yield return null;
            }

            Assert.AreEqual(2, director.RoundNumber, "round 1 should clear after killing its zombies");
            Assert.AreEqual(RoundPhase.Intermission, director.RoundPhaseState);
            Assert.IsTrue(director.IsDoorOpen(doorId));

            Assert.IsTrue(director.RequestStartNextRound(), "start round 2");
            yield return null;
            Assert.IsTrue(director.IsDoorOpen(doorId));
            Assert.IsFalse(director.IsDoorOpen("door2"), "round changes do not open unpaid doors");
            Assert.IsTrue(director.IsHatchUnlocked(hatchId), "linked hatch unlocks with the door");

            bool hatchEligible = false;
            for (int i = 0; i < director.EligibleHatches.Count; i++)
            {
                if (director.EligibleHatches[i].Id == hatchId)
                {
                    hatchEligible = true;
                    break;
                }
            }

            Assert.IsTrue(hatchEligible, "linked hatch joins round 2's eligible snapshot in the same round");

            Assert.AreEqual(SessionCommandResult.Executed, root.Session.RestartSession());
            yield return null;
            Assert.IsFalse(director.IsDoorOpen(doorId), "restart closes the purchased door again");
            Assert.IsFalse(director.IsHatchUnlocked(hatchId), "restart locks the linked hatch again");
        }
    }
}
