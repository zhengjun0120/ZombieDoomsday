// @trace DR-34 DR-35 DR-36 DR-52 DR-59 AC-B2-01 AC-B2-09 AC-B2-10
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

    public sealed class CombatSceneSmokeTests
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
        public IEnumerator CombatScene_Boots_RoundStarts_ZombiesApproach_PauseFreezes_RestartResets()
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

            // Intermission waits for the Start Round button: it must never auto-advance.
            Assert.AreEqual(RoundPhase.Intermission, director.RoundPhaseState, "round 1 waits in intermission");
            Assert.IsTrue(director.CanStartNextRound, "Start Round button is offered during intermission");
            yield return null;
            Assert.AreEqual(RoundPhase.Intermission, director.RoundPhaseState, "intermission must not auto-start");
            Assert.IsTrue(director.RequestStartNextRound(), "clicking Start Round begins round 1");
            yield return null;
            Assert.AreEqual(RoundPhase.Combat, director.RoundPhaseState, "round 1 enters combat after the start request");

            // Wait until the first zombie has spawned.
            float deadline = Time.realtimeSinceStartup + 10f;
            while (director.ActiveZombieCount == 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.AreEqual(RoundPhase.Combat, director.RoundPhaseState, "round 1 should be in combat after intermission");
            Assert.Greater(director.ActiveZombieCount, 0, "expected at least one zombie spawn");
            Assert.AreEqual(1, director.RoundNumber);

            // Map-defense behaviour: the first zombie spawns outside the boarded hatch and tears boards.
            var zombie = director.ActiveZombies[0];
            Assert.IsTrue(zombie.IsTearing, "with full boards the zombie must be tearing outside");
            Assert.Less(zombie.Position.x, -13.5f, "the first zombie spawns west, outside area A");
            yield return null;

            // Pause freezes both player and zombies.
            Assert.AreEqual(SessionCommandResult.Executed, root.Session.TogglePause());
            yield return null;
            Vector2 playerBefore = director.PlayerPosition;
            Vector2 zombieBefore = zombie.Position;
            yield return null;
            yield return null;
            Assert.AreEqual(playerBefore, director.PlayerPosition, "player must not move while paused");
            Assert.AreEqual(zombieBefore, zombie.Position, "zombie must not move while paused");

            Assert.AreEqual(SessionCommandResult.Executed, root.Session.TogglePause());
            yield return null;

            // Restart returns to round 1 intermission with a clean combat world.
            Assert.AreEqual(SessionCommandResult.Executed, root.Session.RestartSession());
            yield return null;
            Assert.AreEqual(SessionPhase.Running, root.Session.CurrentPhase);
            Assert.AreEqual(1, director.RoundNumber, "restart resets to round 1");
            Assert.AreEqual(0, director.ActiveZombieCount, "restart clears all zombies");
            Assert.AreEqual(RoundPhase.Intermission, director.RoundPhaseState);
            Assert.AreEqual(1f, Time.timeScale, 0.0001f);
        }
    }
}
