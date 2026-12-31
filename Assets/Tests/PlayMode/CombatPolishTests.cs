namespace ZombieDoomsday.PlayModeTests
{
    using System.Collections;
    using System.Collections.Generic;
    using System.Linq;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;
    using UnityEngine.UI;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Weapons;
    using ZombieDoomsday.Gameplay.Zombies;
    using ZombieDoomsday.Input;

    public sealed class CombatPolishTests
    {
        [UnityTest]
        public IEnumerator HeldWeapons_StayUprightAndMatchMuzzleInEightDirections()
        {
            yield return SceneManager.LoadSceneAsync("Combat");
            yield return null;
            var player = Object.FindObjectOfType<PlayerView>();
            var gun = player.transform.Find("Visual/Weapon").GetComponent<SpriteRenderer>();
            var configs = Resources.FindObjectsOfTypeAll<WeaponConfigAsset>();
            foreach (var id in new[] { "weapon.pistol", "weapon.rifle" })
            {
                var weapon = configs.First(c => c.ConfigId == id).ToDefinition();
                player.SetWeaponVisual(id);
                for (int i = 0; i < 8; i++)
                {
                    Vector2 dir = Quaternion.Euler(0f, 0f, i * 45f) * Vector2.right;
                    player.Tick(0f, InputSnapshot.Empty, player.Position + dir, 0f, true);
                    if (Mathf.Abs(dir.x) > 0.1f) Assert.AreEqual(dir.x < 0, gun.flipX);
                    if (id == "weapon.rifle")
                        Assert.AreEqual(dir.y < -0.35f ? "wpn_rifle_front" : "wpn_rifle", gun.sprite.name);

                    float tip = (gun.sprite.rect.height - gun.sprite.pivot.y) / gun.sprite.pixelsPerUnit;
                    Vector2 muzzle = gun.transform.TransformPoint(Vector3.up * tip);
                    Assert.Less(Vector2.Distance(player.Position + dir * weapon.MuzzleOffset, muzzle), 0.001f, id);
                }
            }
        }

        [UnityTest]
        public IEnumerator ShotsThroughAllFourHatches_KillOutsideZombiesButLeaveBoardsIntact()
        {
            yield return SceneManager.LoadSceneAsync("Combat");
            yield return null;
            var run = CombatDirector.Instance;
            run.DebugSetGold(600);
            foreach (var door in Object.FindObjectsOfType<DoorView>().Where(d => d.DoorId == "door1" || d.DoorId == "door2"))
                Assert.IsTrue(door.Interact("unlock-" + door.DoorId).IsSuccess);
            for (int day = 1; day <= 2; day++)
            {
                Assert.IsTrue(run.RequestStartNextRound());
                yield return MapDefenseSmokeTests.ClearLobbyWave(run, 6);
            }

            Assert.IsTrue(run.RequestStartNextRound());
            var tested = new HashSet<string>();
            for (int i = 0; i < 4; i++)
            {
                yield return ShootThroughBoards(run, tested);
            }
            CollectionAssert.AreEquivalent(new[] { "hatch_a_1", "hatch_a_2", "hatch_b_1", "hatch_c_1" }, tested);
        }

        private static IEnumerator ShootThroughBoards(CombatDirector run, HashSet<string> tested)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (run.ActiveZombieCount == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.Greater(run.ActiveZombieCount, 0);
            var zombie = run.ActiveZombies.First();
            Assert.IsTrue(tested.Add(zombie.HatchId), zombie.HatchId);
            int before = run.Kills;
            Assert.IsTrue(zombie.IsTearing);
            var hatch = Object.FindObjectsOfType<SpawnHatchView>().Single(h => h.HatchId == zombie.HatchId);
            Vector2 center = hatch.BlockerCollider.bounds.center;
            Vector2 direction = (zombie.Position - center).normalized;
            int boards = run.GetHatchBoards(hatch.HatchId);
            Assert.AreEqual(6, boards);
            // Start just inside the opening. Two units back can overlap the lobby weapon stand.
            Vector2 origin = center - direction;
            Assert.IsFalse(hatch.BlockerCollider.OverlapPoint(origin));
            Assert.IsFalse(hatch.BlockerCollider.OverlapPoint(zombie.Position));
            Assert.IsTrue(Physics2D.LinecastAll(origin, zombie.Position).Any(hit => hit.collider == hatch.BlockerCollider),
                hatch.HatchId + " must be between the muzzle and the zombie");
            var prefab = Resources.FindObjectsOfTypeAll<BulletView>().First(b => !b.gameObject.scene.IsValid());
            var bullet = Object.Instantiate(prefab);
            try
            {
                bullet.gameObject.SetActive(true);
                bullet.Launch(origin, direction, 36f, 9999f, 0.8f,
                    CompositionRoot.Instance.Clock, null);
                deadline = Time.realtimeSinceStartup + 2f;
                while (bullet.IsLaunched && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.IsFalse(bullet.IsLaunched);
                Assert.AreEqual(before + 1, run.Kills, hatch.HatchId);
                Assert.IsFalse(zombie.IsAlive, hatch.HatchId);
                Assert.AreEqual(boards, run.GetHatchBoards(hatch.HatchId));
                Assert.IsTrue(hatch.BlockerCollider.enabled);
            }
            finally
            {
                Object.Destroy(bullet.gameObject);
            }
        }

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
        public IEnumerator Bullets_PassThroughTriggerVolumes()
        {
            yield return SceneManager.LoadSceneAsync("Combat");
            yield return null;
            var prefab = Resources.FindObjectsOfTypeAll<BulletView>().First(b => !b.gameObject.scene.IsValid());
            var bullet = Object.Instantiate(prefab);
            bullet.gameObject.SetActive(true);
            var body = bullet.GetComponent<Rigidbody2D>();
            var zone = new GameObject("Trigger zone");
            var trigger = zone.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(0.5f, 4f);
            var origin = new Vector2(500f, 500f);
            zone.transform.position = origin + Vector2.right * 1.5f;
            try
            {
                var weapon = Resources.FindObjectsOfTypeAll<WeaponConfigAsset>()
                    .Select(w => w.ToDefinition()).First(w => w.WeaponId == "weapon.pistol");
                Physics2D.SyncTransforms();
                bool despawned = false;
                bullet.Launch(origin, Vector2.right, weapon.BulletSpeed, weapon.Damage,
                    weapon.BulletLifetimeSeconds, CompositionRoot.Instance.Clock, _ => despawned = true);
                float deadline = Time.realtimeSinceStartup + 2f;
                while (bullet.IsLaunched && Time.realtimeSinceStartup < deadline
                       && body.position.x < zone.transform.position.x + 1.5f)
                {
                    yield return null;
                }

                Assert.IsTrue(bullet.IsLaunched, "a trigger volume such as the boss spawn zone must not stop shots");
                Assert.Greater(body.position.x, zone.transform.position.x, "bullet crossed the trigger area");
                Assert.IsFalse(despawned, "passing a trigger must not despawn the bullet");
            }
            finally
            {
                Object.Destroy(bullet.gameObject);
                Object.Destroy(zone.gameObject);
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
            var hit = hud.GetComponentsInChildren<Text>().Single(t => t.name == "Score popup");
            Assert.AreEqual("+10", hit.text);
            int before = run.Score;
            zombie.ApplyHit(9999f);
            zombie.ApplyHit(9999f);
            var reward = hud.GetComponentsInChildren<Text>().Single(t => t.name == "Score popup" && t != hit);
            Assert.Greater(reward.fontSize, hit.fontSize);
            Assert.AreEqual("+" + (run.Score - before), reward.text);
            Assert.IsFalse(reward.raycastTarget);

            CompositionRoot.Instance.Session.RestartSession();
            yield return null;
            Assert.IsFalse(edge.enabled);
            Assert.IsFalse(reward.enabled);
            Assert.IsFalse(hit.enabled);
        }
    }
}
