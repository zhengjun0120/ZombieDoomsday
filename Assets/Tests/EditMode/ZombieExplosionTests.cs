// @trace DR-53 DR-57 FR-04-03 SYS-04
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Zombies;

    public sealed class ZombieExplosionTests
    {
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

        private static ZombieDefinition ExploderDefinition()
        {
            return new ZombieDefinition(
                "zombie.exploder", "Exploder", 60f, 1.7f, 12f, 0.85f, 1.1f, 60, 60,
                ZombieMechanicKind.Exploder, 0f, 0f, 0f, 2.5f, 1.5f, 2.5f, 40f);
        }

        [Test]
        public void ExploderPrefab_UsesCompleteDirectionalSheets()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Combat/Zombie.prefab");
            using var view = new SerializedObject(prefab.GetComponent<ZombieView>());
            CheckSheet(view.FindProperty("exploderWalkSprites"), "walk", 6);
            CheckSheet(view.FindProperty("exploderAttackSprites"), "attack", 3);
        }

        private static void CheckSheet(SerializedProperty sheet, string action, int frames)
        {
            Assert.AreEqual(CharacterVisualMath.UniqueDirectionCount * frames, sheet.arraySize);
            for (int i = 0; i < sheet.arraySize; i++)
            {
                string expected = $"exploder_{action}_d{i / frames}_f{i % frames}";
                var sprite = sheet.GetArrayElementAtIndex(i).objectReferenceValue as Sprite;
                Assert.IsNotNull(sprite, expected);
                Assert.AreEqual(expected, sprite.name);
                Assert.AreEqual(16f, sprite.pixelsPerUnit);
                Assert.AreEqual(new Vector2(32, 32), sprite.rect.size);
                Assert.AreEqual(new Vector2(16, 16), sprite.pivot);
                Assert.AreEqual(FilterMode.Point, sprite.texture.filterMode);
                Assert.AreEqual(1, sprite.texture.mipmapCount);
            }
        }

        [Test]
        public void Exploder_Mechanic_IsRegistered_AndMeleeAttacksInRange()
        {
            var definition = ExploderDefinition();
            var runtime = new ZombieRuntime(definition, 1f, 1f);
            var mechanic = ZombieMechanicRegistry.Resolve(ZombieMechanicKind.Exploder);
            Assert.AreEqual(ZombieMechanicKind.Exploder, mechanic.Kind);
            Assert.AreEqual(0.85f, mechanic.StopDistance(definition), 0.0001f);
            Assert.AreEqual(0.85f, mechanic.MaxAttackDistance(definition), 0.0001f);

            var host = new FakeHost { Distance = 1.2f };
            Assert.IsFalse(mechanic.TryAttack(definition, runtime, host), "out of range");
            host.Distance = 0.6f;
            Assert.IsTrue(mechanic.TryAttack(definition, runtime, host));
            Assert.AreEqual(1, host.MeleeHits);
            Assert.AreEqual(12f, host.LastMeleeDamage, 0.0001f);
            Assert.IsFalse(mechanic.TryAttack(definition, runtime, host), "cooldown blocks the next hit");
        }

        [Test]
        public void ExploderDefinition_CarriesBodyScaleAndExplosionStats()
        {
            var definition = ExploderDefinition();
            Assert.AreEqual(1.5f, definition.BodyScale, 0.0001f, "1.5x normal zombie body size");
            Assert.AreEqual(2.5f, definition.ExplosionRadius, 0.0001f);
            Assert.AreEqual(40f, definition.ExplosionDamage, 0.0001f);
        }

        [Test]
        public void ExplosionRules_DamageOnlyInsideRadius()
        {
            float damage;
            Assert.IsTrue(ZombieExplosionRules.TryGetPlayerDamage(2.5f, 40f, Vector2.zero, new Vector2(1.5f, 1.5f), out damage));
            Assert.AreEqual(40f, damage, 0.0001f);

            Assert.IsTrue(ZombieExplosionRules.TryGetPlayerDamage(2.5f, 40f, Vector2.zero, new Vector2(2.5f, 0f), out damage), "edge is inside");
            Assert.AreEqual(40f, damage, 0.0001f);

            Assert.IsFalse(ZombieExplosionRules.TryGetPlayerDamage(2.5f, 40f, Vector2.zero, new Vector2(2.6f, 0f), out damage));
            Assert.AreEqual(0f, damage, 0.0001f, "outside the radius takes no damage");
        }

        [Test]
        public void ExplosionRules_ZeroRadiusOrDamage_NeverHits()
        {
            float damage;
            Assert.IsFalse(ZombieExplosionRules.TryGetPlayerDamage(0f, 40f, Vector2.zero, Vector2.zero, out damage));
            Assert.IsFalse(ZombieExplosionRules.TryGetPlayerDamage(2.5f, 0f, Vector2.zero, Vector2.zero, out damage));
            Assert.IsFalse(ZombieExplosionRules.TryGetPlayerDamage(-1f, 40f, Vector2.zero, Vector2.zero, out damage));
            Assert.IsFalse(ZombieExplosionRules.TryGetPlayerDamage(2.5f, -5f, Vector2.zero, Vector2.zero, out damage));
        }

        [Test]
        public void ExploderConfigAsset_DefaultsTo150PercentBodyAndExplosion()
        {
            var asset = ScriptableObject.CreateInstance<ExploderZombieConfigAsset>();
            try
            {
                Assert.AreEqual(ZombieMechanicKind.Exploder, asset.MechanicKind);
                ZombieDefinition definition = asset.ToDefinition();
                Assert.AreEqual(ZombieMechanicKind.Exploder, definition.Mechanic);
                Assert.AreEqual(1.5f, definition.BodyScale, 0.0001f);
                Assert.AreEqual(2.5f, definition.ExplosionRadius, 0.0001f);
                Assert.AreEqual(40f, definition.ExplosionDamage, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(asset);
            }
        }
    }
}
