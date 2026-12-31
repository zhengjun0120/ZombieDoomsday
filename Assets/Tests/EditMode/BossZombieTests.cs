// @trace DR-53 DR-54 DR-57 FR-04-03 SYS-04
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Zombies;

    public sealed class BossZombieTests
    {
        [TestCase("Walk", 6)]
        [TestCase("Attack", 3)]
        [TestCase("Ranged", 3)]
        [TestCase("Dash", 6)]
        [TestCase("Charge", 3)]
        public void BossPrefab_HasOrderedDirectionalFrames(string action, int frames)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Combat/Zombie.prefab");
            using var view = new SerializedObject(prefab.GetComponent<ZombieView>());
            var sheet = view.FindProperty($"boss{action}Sprites");
            Assert.AreEqual(CharacterVisualMath.UniqueDirectionCount * frames, sheet.arraySize);
            for (int i = 0; i < sheet.arraySize; i++)
            {
                int row = i / frames;
                int column = i % frames;
                string expected = $"boss_{action.ToLowerInvariant()}_d{row}_f{column}";
                var sprite = sheet.GetArrayElementAtIndex(i).objectReferenceValue as Sprite;
                Assert.IsNotNull(sprite, expected);
                Assert.AreEqual(expected, sprite.name);
                Assert.AreEqual(new Rect(56 * column, 48 * (4 - row), 56, 48), sprite.rect);
                Assert.AreEqual(new Vector2(28, 24), sprite.pivot);
                Assert.AreEqual(16f, sprite.pixelsPerUnit);
                Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode);
                Assert.AreEqual(1, sprite.texture.mipmapCount);
            }
        }

        private sealed class FakeHost : IZombieAttackHost
        {
            public float Distance;
            public int MeleeHits;
            public float LastMeleeDamage;

            public float DistanceToTarget => Distance;
            public bool HasLineOfSight => true;

            public void DealMeleeDamage(float damage)
            {
                MeleeHits++;
                LastMeleeDamage = damage;
            }

            public void FireProjectileAtTarget(float speed, float damage, float lifetime)
            {
            }
        }

        private static BossSkillDefinition Skills(
            float rangedDuration = 3f,
            float rangedCooldown = 8f,
            float rangedRange = 9f,
            float rangedDamage = 14f,
            float rangedInterval = 1f,
            float dashSpeed = 10f,
            float dashDamage = 25f,
            float dashCooldown = 7f,
            float dashTrigger = 9f,
            float dashMax = 3f,
            float explodeCharge = 2f,
            float explodeRadius = 3.5f,
            float explodeDamage = 45f,
            float explodeCooldown = 12f,
            float explodeTrigger = 5f)
        {
            return new BossSkillDefinition(
                new BossRangedSkillDefinition(rangedDuration, rangedCooldown, rangedRange, rangedDamage, rangedInterval, 9f, 3f),
                new BossDashSkillDefinition(dashSpeed, dashDamage, dashCooldown, dashTrigger, dashMax),
                new BossExplodeSkillDefinition(explodeCharge, explodeRadius, explodeDamage, explodeCooldown, explodeTrigger));
        }

        private static ZombieDefinition BossDefinition()
        {
            return new ZombieDefinition(
                "zombie.boss", "Boss", 600f, 1.4f, 20f, 1f, 1.2f, 500, 500,
                ZombieMechanicKind.Boss, 0f, 0f, 0f, 1.5f, 2.2f, 0f, 0f, Skills());
        }

        [Test]
        public void BossMechanic_IsRegistered_AndMeleeAttacksInRange()
        {
            var definition = BossDefinition();
            var runtime = new ZombieRuntime(definition, 1f, 1f);
            var mechanic = ZombieMechanicRegistry.Resolve(ZombieMechanicKind.Boss);

            Assert.AreEqual(ZombieMechanicKind.Boss, mechanic.Kind);
            Assert.AreEqual(1f, mechanic.StopDistance(definition), 0.0001f, "boss default state uses melee range");
            Assert.AreEqual(1f, mechanic.MaxAttackDistance(definition), 0.0001f);

            var host = new FakeHost { Distance = 1.4f };
            Assert.IsFalse(mechanic.TryAttack(definition, runtime, host), "out of melee range");
            host.Distance = 0.7f;
            Assert.IsTrue(mechanic.TryAttack(definition, runtime, host));
            Assert.AreEqual(1, host.MeleeHits);
            Assert.AreEqual(20f, host.LastMeleeDamage, 0.0001f);
            Assert.IsFalse(mechanic.TryAttack(definition, runtime, host), "cooldown blocks the next hit");
        }

        [Test]
        public void BossDefinition_CarriesSkillSettings_AndHasNoDeathExplosion()
        {
            ZombieDefinition definition = BossDefinition();

            Assert.AreEqual(ZombieMechanicKind.Boss, definition.Mechanic);
            Assert.AreEqual(2.2f, definition.BodyScale, 0.0001f);
            Assert.AreEqual(0f, definition.ExplosionRadius, 0.0001f, "boss explosion is a skill, not a death explosion");
            Assert.AreEqual(0f, definition.ExplosionDamage, 0.0001f);

            Assert.AreEqual(3f, definition.Boss.Ranged.Duration, 0.0001f);
            Assert.AreEqual(8f, definition.Boss.Ranged.Cooldown, 0.0001f);
            Assert.AreEqual(9f, definition.Boss.Ranged.AttackRange, 0.0001f);
            Assert.AreEqual(14f, definition.Boss.Ranged.Damage, 0.0001f);
            Assert.AreEqual(1f, definition.Boss.Ranged.AttackInterval, 0.0001f);
            Assert.AreEqual(10f, definition.Boss.Dash.Speed, 0.0001f);
            Assert.AreEqual(25f, definition.Boss.Dash.Damage, 0.0001f);
            Assert.AreEqual(7f, definition.Boss.Dash.Cooldown, 0.0001f);
            Assert.AreEqual(2f, definition.Boss.Explode.ChargeSeconds, 0.0001f);
            Assert.AreEqual(3.5f, definition.Boss.Explode.Radius, 0.0001f);
            Assert.AreEqual(45f, definition.Boss.Explode.Damage, 0.0001f);
            Assert.AreEqual(12f, definition.Boss.Explode.Cooldown, 0.0001f);
        }

        [Test]
        public void BossSkills_RespectTriggerRanges_WithExplodePriority()
        {
            var rangedOnly = new BossZombieSkills(Skills(dashTrigger: 5f, explodeTrigger: 3f));
            Assert.AreEqual(BossSkillState.None, rangedOnly.Tick(0f, 12f, true), "no skill in range at 12 units");
            Assert.AreEqual(BossSkillState.Ranged, rangedOnly.Tick(0f, 8f, true), "ranged is the only skill in range at 8 units");

            var dashFirst = new BossZombieSkills(Skills(dashTrigger: 9f, explodeTrigger: 5f));
            Assert.AreEqual(BossSkillState.Dash, dashFirst.Tick(0f, 8f, true), "dash outranks ranged when both are in range");

            var close = new BossZombieSkills(Skills());
            Assert.AreEqual(BossSkillState.Explode, close.Tick(0f, 3f, true), "explode outranks dash when the player is close");
        }

        [Test]
        public void BossSkills_RangedMode_LastsDuration_ShootsOnInterval_ThenCooldown()
        {
            var skills = new BossZombieSkills(Skills(rangedDuration: 2f, rangedCooldown: 5f, rangedInterval: 1f, dashTrigger: 0f, explodeTrigger: 0f));

            Assert.AreEqual(BossSkillState.None, skills.Tick(0f, 4f, false), "no line of sight -> no ranged mode");

            Assert.AreEqual(BossSkillState.Ranged, skills.Tick(0f, 4f, true));
            Assert.IsTrue(skills.RangedAttackReady, "first shot is ready immediately");
            skills.NotifyRangedShot();
            Assert.IsFalse(skills.RangedAttackReady, "shot interval blocks the next shot");

            skills.Tick(0.5f, 4f, true);
            Assert.AreEqual(BossSkillState.Ranged, skills.State, "stays in ranged mode for its duration");
            Assert.IsFalse(skills.RangedAttackReady);
            skills.Tick(0.5f, 4f, true);
            Assert.IsTrue(skills.RangedAttackReady, "next shot ready after the interval");

            Assert.AreEqual(BossSkillState.None, skills.Tick(1f, 4f, true), "ranged mode ends after its duration");
            Assert.AreEqual(5f, skills.RangedCooldown, 0.0001f, "cooldown starts when the mode ends");

            Assert.AreEqual(BossSkillState.None, skills.Tick(4.9f, 4f, true), "cooldown still blocks");
            Assert.AreEqual(BossSkillState.Ranged, skills.Tick(0.1f, 4f, true), "can switch to ranged mode again after the cooldown");
        }

        [Test]
        public void BossSkills_Dash_StartsInRange_HitsOnce_EndsAtWallOrTimeout()
        {
            var skills = new BossZombieSkills(Skills(rangedDuration: 0f, explodeTrigger: 0f, dashMax: 3f, dashCooldown: 7f));

            Assert.AreEqual(BossSkillState.Dash, skills.Tick(0f, 5f, true));
            Assert.IsTrue(skills.TryMarkDashHitPlayer(), "first contact damages the player");
            Assert.IsFalse(skills.TryMarkDashHitPlayer(), "the same dash never damages twice");

            skills.EndDash();
            Assert.AreEqual(BossSkillState.None, skills.State, "hitting a wall ends the dash");
            Assert.AreEqual(7f, skills.DashCooldown, 0.0001f, "dash cooldown starts when the dash ends");
            Assert.IsFalse(skills.TryMarkDashHitPlayer(), "no dash hit outside a dash");

            Assert.AreEqual(BossSkillState.None, skills.Tick(6.9f, 5f, true), "dash cooldown still blocks");
            Assert.AreEqual(BossSkillState.Dash, skills.Tick(0.1f, 5f, true), "dash is available again after the cooldown");

            Assert.AreEqual(BossSkillState.None, skills.Tick(3f, 5f, true), "a dash that never hits a wall stops at its max duration");
        }

        [Test]
        public void BossSkills_Explode_ChargesThenTriggersOnce_ThenCooldown()
        {
            var skills = new BossZombieSkills(Skills(rangedDuration: 0f, dashTrigger: 0f, explodeCharge: 2f, explodeCooldown: 10f, explodeTrigger: 5f));

            Assert.AreEqual(BossSkillState.Explode, skills.Tick(0f, 4f, true));
            Assert.IsFalse(skills.ConsumeExplosionTrigger(), "explosion waits for the charge time");

            Assert.AreEqual(BossSkillState.Explode, skills.Tick(1f, 4f, true));
            Assert.IsFalse(skills.ConsumeExplosionTrigger(), "still charging after 1s");

            Assert.AreEqual(BossSkillState.None, skills.Tick(1f, 4f, true), "charge completes after 2s");
            Assert.IsTrue(skills.ConsumeExplosionTrigger(), "blast fires exactly once when the charge completes");
            Assert.IsFalse(skills.ConsumeExplosionTrigger(), "the blast trigger is consumed");
            Assert.AreEqual(10f, skills.ExplodeCooldown, 0.0001f, "explode cooldown starts when the blast fires");

            Assert.AreEqual(BossSkillState.None, skills.Tick(9.9f, 4f, true), "explode cooldown still blocks");
            Assert.AreEqual(BossSkillState.Explode, skills.Tick(0.1f, 4f, true), "explode is available again after the cooldown");

            var outOfRange = new BossZombieSkills(Skills(rangedDuration: 0f, dashTrigger: 0f, explodeTrigger: 5f));
            Assert.AreEqual(BossSkillState.None, outOfRange.Tick(0f, 6f, true), "never explodes outside its trigger range");
        }

        [Test]
        public void BossConfigAsset_DefaultsToTunableSkillNumbers()
        {
            var asset = ScriptableObject.CreateInstance<BossZombieConfigAsset>();
            try
            {
                Assert.AreEqual(ZombieMechanicKind.Boss, asset.MechanicKind);
                ZombieDefinition definition = asset.ToDefinition();
                Assert.AreEqual(ZombieMechanicKind.Boss, definition.Mechanic);
                Assert.AreEqual(2.2f, definition.BodyScale, 0.0001f);
                Assert.AreEqual(0f, definition.ExplosionRadius, 0.0001f);
                Assert.AreEqual(3.5f, definition.Boss.Ranged.Duration, 0.0001f);
                Assert.AreEqual(8f, definition.Boss.Ranged.Cooldown, 0.0001f);
                Assert.AreEqual(9f, definition.Boss.Ranged.AttackRange, 0.0001f);
                Assert.AreEqual(14f, definition.Boss.Ranged.Damage, 0.0001f);
                Assert.AreEqual(0.8f, definition.Boss.Ranged.AttackInterval, 0.0001f);
                Assert.AreEqual(10f, definition.Boss.Dash.Speed, 0.0001f);
                Assert.AreEqual(25f, definition.Boss.Dash.Damage, 0.0001f);
                Assert.AreEqual(7f, definition.Boss.Dash.Cooldown, 0.0001f);
                Assert.AreEqual(9f, definition.Boss.Dash.TriggerRange, 0.0001f);
                Assert.AreEqual(3f, definition.Boss.Dash.MaxDuration, 0.0001f);
                Assert.AreEqual(2f, definition.Boss.Explode.ChargeSeconds, 0.0001f);
                Assert.AreEqual(3.5f, definition.Boss.Explode.Radius, 0.0001f);
                Assert.AreEqual(45f, definition.Boss.Explode.Damage, 0.0001f);
                Assert.AreEqual(12f, definition.Boss.Explode.Cooldown, 0.0001f);
                Assert.AreEqual(5f, definition.Boss.Explode.TriggerRange, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }
    }
}
