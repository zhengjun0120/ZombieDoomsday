// @trace DR-178 DR-181 DR-185 AC-B5-01 AC-B5-16 SYS-14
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

    public sealed class GrowthLoopSmokeTests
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
        public IEnumerator CombatScene_StartsWithCleanGrowthState_AndRestartResetsIt()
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

            // Fresh growth state.
            Assert.AreEqual(0, director.OwnedDrinkCount, "fresh run owns no drinks");
            Assert.AreEqual(0, director.RevivesAvailable, "fresh run has no revives");
            Assert.IsFalse(director.IsDoubleDamageActive);
            Assert.IsFalse(director.IsInfiniteAmmoActive);
            Assert.AreEqual(0, director.ActiveDropCount, "fresh run has no drops");
            Assert.AreEqual(string.Empty, director.ToastText, "fresh run has no toast");
            Assert.AreEqual(InteractionPromptKind.None, director.CurrentPrompt.Kind, "player starts far from any interactable");
            Assert.IsFalse(director.IsCurrentWeaponDeviceUpgraded);
            Assert.AreEqual(0, director.CurrentWeaponMysteryStacks);

            Assert.IsTrue(director.RequestStartNextRound(), "start round 1 from the intermission");
            yield return null;

            float deadline = Time.realtimeSinceStartup + 10f;
            while (director.ActiveZombieCount == 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.Greater(director.ActiveZombieCount, 0, "expected at least one zombie spawn");

            // Kill rewards still work (regression of batch 3 economy).
            var zombie = director.ActiveZombies[0];
            int scoreBefore = director.Score;
            int goldBefore = director.Gold;
            zombie.ApplyHit(9999f, 9001L);
            yield return null;
            Assert.Greater(director.Score, scoreBefore, "a kill must grant score");
            Assert.AreEqual(director.Score - scoreBefore, director.Gold - goldBefore, "gold gain must equal score gain");

            // Restart resets every growth state.
            Assert.AreEqual(SessionCommandResult.Executed, root.Session.RestartSession());
            yield return null;
            Assert.AreEqual(SessionPhase.Running, root.Session.CurrentPhase);
            Assert.AreEqual(0, director.OwnedDrinkCount, "restart clears drinks");
            Assert.AreEqual(0, director.RevivesAvailable, "restart clears revive rations");
            Assert.IsFalse(director.IsDoubleDamageActive);
            Assert.IsFalse(director.IsInfiniteAmmoActive);
            Assert.AreEqual(0, director.ActiveDropCount, "restart clears drops");
            Assert.AreEqual(string.Empty, director.ToastText, "restart clears toast");
            Assert.IsFalse(director.IsCurrentWeaponDeviceUpgraded, "restart clears device upgrades");
            Assert.AreEqual(0, director.CurrentWeaponMysteryStacks, "restart clears mystery upgrades");
        }
    }
}
