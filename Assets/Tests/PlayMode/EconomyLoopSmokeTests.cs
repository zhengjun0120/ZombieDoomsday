// @trace DR-68 DR-69 DR-70 DR-71 DR-73 DR-74 DR-80 AC-B3-02 SYS-06
namespace ZombieDoomsday.PlayModeTests
{
    using System.Collections;
    using System.Linq;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Weapons;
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
        public IEnumerator RifleSupply_RefillsOnlyRifleWhileHoldingShotgun()
        {
            yield return SceneManager.LoadSceneAsync(SceneName);
            yield return null;
            var run = CombatDirector.Instance;
            var inventory = (WeaponInventory)typeof(CombatDirector)
                .GetField("inventory", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(run);
            var shops = Object.FindObjectsOfType<WeaponPurchasePointView>().ToDictionary(s => s.WeaponConfig.ConfigId);
            var rifleShop = shops["weapon.rifle"];
            var shotgunShop = shops["weapon.shotgun"];
            var controller = Object.FindObjectOfType<InteractionController>();

            run.DebugSetGold(1200);
            Assert.IsTrue(controller.Tick(rifleShop.Position, true, false, 0, false).IsSuccess);
            Assert.AreEqual(800, run.Gold);
            Assert.AreEqual("weapon.rifle", run.CurrentWeaponId);
            var rifle = inventory.Current;
            rifle.TryFire();
            rifle.TryReload();
            rifle.Tick(5);
            rifle.TryFire();
            Assert.AreEqual(23, rifle.AmmoInMagazine);
            Assert.AreEqual(119, rifle.ReserveAmmo);

            Assert.IsTrue(controller.Tick(shotgunShop.Position, true, false, 0, false).IsSuccess);
            Assert.AreEqual(0, run.Gold);
            Assert.AreEqual("weapon.shotgun", run.CurrentWeaponId);
            inventory.Current.TryFire();
            Assert.IsFalse(controller.Tick(rifleShop.Position, true, false, 0, false).IsSuccess);
            Assert.AreEqual(InteractionPromptKind.WeaponRefillInsufficientGold, controller.CurrentPrompt.Kind);
            Assert.AreEqual(100, controller.CurrentPrompt.Cost);
            Assert.IsFalse(rifle.IsAmmoFull);
            run.DebugSetGold(200);
            Assert.IsTrue(controller.Tick(rifleShop.Position, true, false, 0, false).IsSuccess);
            Assert.IsTrue(rifle.IsAmmoFull);
            Assert.AreEqual("weapon.shotgun", run.CurrentWeaponId);
            Assert.AreEqual(5, run.AmmoInMagazine);
            Assert.AreEqual(InteractionPromptKind.WeaponAmmoFull, controller.CurrentPrompt.Kind);
            Assert.IsFalse(controller.Tick(rifleShop.Position, true, false, 0, false).IsSuccess);
            Assert.AreEqual(100, run.Gold);
            Assert.AreEqual(0, run.Score);
        }

        [UnityTest]
        public IEnumerator HitsGrantScoreAndGold_KillAddsBonus_AndRestartResets()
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
            Assert.AreEqual(director.DebugStartingGold, director.Gold, "fresh run starts with the configured debug starting gold");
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

            zombie.ApplyHit(0f);
            zombie.ApplyHit(-1f);
            Assert.AreEqual(scoreBefore, director.Score);
            Assert.AreEqual(goldBefore, director.Gold);
            zombie.ApplyHit(1f);
            zombie.ApplyHit(1f);
            yield return null;
            Assert.AreEqual(scoreBefore + 20, director.Score);
            Assert.AreEqual(0, director.Kills);
            Assert.AreEqual(goldBefore + 20, director.Gold);
            int expectedScore = zombie.KillScore + 10;
            int expectedGold = zombie.KillGold + 10;

            int scoreBeforeKill = director.Score;
            int goldBeforeKill = director.Gold;
            zombie.ApplyHit(9999f); // lethal hit
            yield return null;
            int killScore = director.Score - scoreBeforeKill;
            int killGold = director.Gold - goldBeforeKill;
            Assert.AreEqual(expectedScore, killScore);
            Assert.AreEqual(expectedGold, killGold);

            zombie.ApplyHit(9999f); // dead target ignores further hits
            yield return null;
            Assert.AreEqual(scoreBeforeKill + killScore, director.Score, "a dead zombie must not grant more rewards");
            Assert.AreEqual(goldBeforeKill + killGold, director.Gold, "a dead zombie must not grant more gold");

            Assert.AreEqual(SessionCommandResult.Executed, root.Session.RestartSession());
            yield return null;
            Assert.AreEqual(0, director.Score, "restart resets score");
            Assert.AreEqual(director.DebugStartingGold, director.Gold, "restart re-applies the configured debug starting gold");
            Assert.AreEqual(1, director.RoundNumber, "restart returns to round 1");
        }

        [UnityTest]
        public IEnumerator DebugGold_SetAndAdd_ApplyImmediately_LeaveScoreUntouched_AndRestartReappliesStartingGold()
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
            Assert.AreEqual(director.DebugStartingGold, director.Gold, "run starts with the configured debug starting gold");
            Assert.AreEqual(0, director.Score, "debug gold never touches score");

            Assert.IsTrue(director.DebugSetGold(1234), "debug set works during a running session");
            Assert.AreEqual(1234, director.Gold);
            Assert.AreEqual(0, director.Score, "setting debug gold never changes score");

            Assert.IsTrue(director.DebugAddGold(250), "debug add works during a running session");
            Assert.AreEqual(1484, director.Gold);

            Assert.IsTrue(director.DebugAddGold(-5000), "negative additions are accepted and clamped");
            Assert.AreEqual(0, director.Gold, "gold never goes below zero");

            Assert.IsTrue(director.DebugSetGold(999999999), "over-large debug gold is clamped");
            Assert.AreEqual(9999999, director.Gold, "debug gold is capped at 9,999,999");

            Assert.AreEqual(SessionCommandResult.Executed, root.Session.RestartSession());
            yield return null;
            Assert.AreEqual(director.DebugStartingGold, director.Gold, "restart re-applies the configured debug starting gold");
            Assert.AreEqual(0, director.Score, "restart resets score");
        }
    }
}
