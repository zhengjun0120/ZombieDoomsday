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
    using ZombieDoomsday.Gameplay.Weapons;
    using ZombieDoomsday.Gameplay.Zombies;

    public sealed class CombatPolishTests
    {
        [UnityTest]
        public IEnumerator FastBullets_StopAtThinWallBetweenPhysicsSteps()
        {
            yield return SceneManager.LoadSceneAsync("Combat");
            yield return null;
            var prefab = Resources.FindObjectsOfTypeAll<BulletView>().First(b => !b.gameObject.scene.IsValid());
            var bullet = Object.Instantiate(prefab);
            bullet.gameObject.SetActive(true);
            var body = bullet.GetComponent<Rigidbody2D>();
            var wall = new GameObject("Thin wall").AddComponent<BoxCollider2D>();
            wall.size = new Vector2(0.04f, 1f);
            var origin = new Vector2(500, 500);
            var weapons = Resources.FindObjectsOfTypeAll<WeaponConfigAsset>().Select(w => w.ToDefinition()).ToArray();
            try
            {
                foreach (string id in new[] { "weapon.pistol", "weapon.rifle" })
                {
                    var weapon = weapons.First(w => w.WeaponId == id);
                    float step = weapon.BulletSpeed * Time.fixedDeltaTime;
                    wall.transform.position = origin + Vector2.right * (1.5f * step);
                    Physics2D.SyncTransforms();
                    int impacts = 0;
                    float lastPosition = 0;
                    bullet.Launch(origin, Vector2.right, weapon.BulletSpeed, weapon.Damage,
                        weapon.BulletLifetimeSeconds, CompositionRoot.Instance.Clock, _ =>
                        {
                            lastPosition = body.position.x;
                            impacts++;
                        });
                    float deadline = Time.realtimeSinceStartup + 2f;
                    while (bullet.IsLaunched && Time.realtimeSinceStartup < deadline) yield return null;
                    Assert.IsFalse(bullet.IsLaunched, id);
                    Assert.AreEqual(1, impacts, id);
                    // One clear step, then the sweep must stop before crossing the wall.
                    Assert.AreEqual(origin.x + step, lastPosition, 0.001f, id);
                }
            }
            finally
            {
                Object.Destroy(bullet.gameObject);
                Object.Destroy(wall.gameObject);
            }
        }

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
