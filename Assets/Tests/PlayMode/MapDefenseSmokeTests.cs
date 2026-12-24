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

            // Intermission waits for the Start Round button; eligible hatches are snapshotted at round start.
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
    }
}
