// @trace DR-68 DR-69 DR-70 DR-71 DR-73 DR-74 DR-80 AC-B3-02 SYS-06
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
    using ZombieDoomsday.Session;

    public sealed class EconomyLoopSmokeTests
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
        public IEnumerator KillRewards_GrantScoreAndGold_OnlyOnKill_AndResetOnRestart()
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

            Assert.AreEqual(0, director.Score, "fresh run starts with zero score");
            Assert.AreEqual(0, director.Gold, "fresh run starts with zero gold");
            Assert.AreEqual(InteractionPromptKind.None, director.CurrentPrompt.Kind, "player starts far from any interactable");

            Assert.IsTrue(director.RequestStartNextRound(), "start round 1 from the intermission");
            yield return null;

            float deadline = Time.realtimeSinceStartup + 10f;
            while (director.ActiveZombieCount == 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.Greater(director.ActiveZombieCount, 0, "expected at least one zombie spawn");

            var zombie = director.ActiveZombies[0];
            int scoreBefore = director.Score;
            int goldBefore = director.Gold;

            zombie.ApplyHit(1f); // non-lethal hit
            yield return null;
            Assert.AreEqual(scoreBefore, director.Score, "a non-lethal hit must not grant score");
            Assert.AreEqual(goldBefore, director.Gold, "a non-lethal hit must not grant gold");

            int scoreBeforeKill = director.Score;
            int goldBeforeKill = director.Gold;
            zombie.ApplyHit(9999f); // lethal hit
            yield return null;
            int killScore = director.Score - scoreBeforeKill;
            int killGold = director.Gold - goldBeforeKill;
            Assert.Greater(killScore, 0, "a kill must grant score");
            Assert.Greater(killGold, 0, "a kill must grant gold");

            zombie.ApplyHit(9999f); // dead target ignores further hits
            yield return null;
            Assert.AreEqual(scoreBeforeKill + killScore, director.Score, "a dead zombie must not grant more rewards");
            Assert.AreEqual(goldBeforeKill + killGold, director.Gold, "a dead zombie must not grant more gold");

            Assert.AreEqual(SessionCommandResult.Executed, root.Session.RestartSession());
            yield return null;
            Assert.AreEqual(0, director.Score, "restart resets score");
            Assert.AreEqual(0, director.Gold, "restart resets gold");
            Assert.AreEqual(1, director.RoundNumber, "restart returns to round 1");
        }
    }
}
