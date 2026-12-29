namespace ZombieDoomsday.PlayModeTests
{
    using System.Collections;
    using System.Linq;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;
    using UnityEngine.UI;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Zombies;

    public sealed class CombatPolishTests
    {
        [UnityTest]
        public IEnumerator DamageFlashAndReward_FollowCombatAndResetOnRestart()
        {
            yield return SceneManager.LoadSceneAsync("Combat");
            yield return null;
            var run = CombatDirector.Instance;
            var hud = Object.FindObjectOfType<CombatHudView>();
            Assert.NotNull(Resources.Load<Sprite>("CombatFx/fx_streak"));
            foreach (var label in hud.GetComponentsInChildren<Text>(true))
                StringAssert.Contains("fusionpixel", label.font.name.ToLowerInvariant().Replace("-", "").Replace(" ", ""));

            Assert.IsTrue(run.RequestStartNextRound());
            float deadline = Time.realtimeSinceStartup + 10f;
            while (run.ActiveZombieCount == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.Greater(run.ActiveZombieCount, 0);
            var zombie = run.ActiveZombies[0];
            ((IZombieAttackHost)zombie).DealMeleeDamage(10f);
            yield return null;
            var edge = hud.transform.Find("Damage").GetComponent<Image>();
            Assert.IsTrue(edge.enabled);
            Assert.IsFalse(edge.raycastTarget);

            zombie.ApplyHit(1f);
            Assert.IsTrue(zombie.GetComponentsInChildren<SpriteRenderer>()
                .Any(r => r.sharedMaterial.shader.name == "ZombieDoomsday/HitFlash"));
            Assert.IsNull(hud.transform.Find("Kill score"));
            int before = run.Score;
            zombie.ApplyHit(9999f);
            zombie.ApplyHit(9999f);
            var reward = hud.GetComponentsInChildren<Text>().Single(t => t.name == "Kill score");
            Assert.AreEqual("+" + (run.Score - before), reward.text);
            Assert.IsFalse(reward.raycastTarget);

            CompositionRoot.Instance.Session.RestartSession();
            yield return null;
            Assert.IsFalse(edge.enabled);
            Assert.IsFalse(reward.enabled);
        }
    }
}
