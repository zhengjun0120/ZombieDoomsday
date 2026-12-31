// @trace DR-52 DR-53 FR-04-03 SYS-04
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Rounds;
    using ZombieDoomsday.Gameplay.Zombies;

    public sealed class BossSpawnZoneTests
    {
        [Test]
        public void Zone_TriggersOnce_WhenPlayerStepsInside()
        {
            var logic = new BossSpawnZoneLogic(new Rect(57f, -40f, 31f, 5f), new Vector2(71.5f, -48.5f));

            Assert.AreEqual(new Vector2(71.5f, -48.5f), logic.SpawnPoint, "spawn point is kept verbatim");
            Assert.IsFalse(logic.Triggered);
            Assert.IsFalse(logic.TryTrigger(new Vector2(72f, -30f)), "north of the room is outside");
            Assert.IsFalse(logic.Triggered, "walking outside never arms the zone");
            Assert.IsTrue(logic.TryTrigger(new Vector2(72f, -38f)), "first step inside the room fires");
            Assert.IsTrue(logic.Triggered);
            Assert.IsFalse(logic.TryTrigger(new Vector2(72f, -38f)), "stays fired: no second boss");
            Assert.IsFalse(logic.TryTrigger(new Vector2(60f, -39f)), "still one-shot elsewhere inside");
        }

        [Test]
        public void Zone_Contains_UsesRectangleEdges()
        {
            var logic = new BossSpawnZoneLogic(new Rect(0f, 0f, 2f, 2f), Vector2.zero);

            Assert.IsTrue(logic.Contains(new Vector2(0f, 0f)), "min edge is inside");
            Assert.IsTrue(logic.Contains(new Vector2(1.99f, 1.99f)));
            Assert.IsFalse(logic.Contains(new Vector2(2f, 1f)), "max edge is outside");
            Assert.IsFalse(logic.Contains(new Vector2(-0.01f, 1f)));
        }

        [Test]
        public void Zone_Reset_RearmsForNextRun()
        {
            var logic = new BossSpawnZoneLogic(new Rect(0f, 0f, 2f, 2f), Vector2.zero);

            Assert.IsTrue(logic.TryTrigger(new Vector2(1f, 1f)));
            logic.Reset();
            Assert.IsFalse(logic.Triggered);
            Assert.IsTrue(logic.TryTrigger(new Vector2(1f, 1f)), "the next run can trigger the zone again");
        }

        [Test]
        public void Zone_EmptyArea_NeverTriggers()
        {
            var logic = new BossSpawnZoneLogic(new Rect(0f, 0f, 0f, 0f), Vector2.zero);

            Assert.IsFalse(logic.TryTrigger(new Vector2(0f, 0f)), "a zero-sized zone is inert");
            Assert.IsFalse(logic.Triggered);
        }

        [Test]
        public void ExternalBossSpawn_OnlyCountsDuringCombat_AndDelaysRoundClear()
        {
            var flow = new RoundFlow(1f, new[] { new RoundDefinition(1, 1f, 1, 1f, 1f) });
            flow.StartNewSession();

            Assert.IsFalse(flow.NotifyExternalSpawn(), "intermission spawns do not count toward a round");
            Assert.AreEqual(0, flow.AliveZombies);
            Assert.IsTrue(flow.StartNextRound());

            Assert.AreEqual(1, flow.RequestSpawns(0f));
            Assert.IsTrue(flow.NotifyExternalSpawn(), "a boss spawned mid-round joins the alive counter");
            Assert.AreEqual(2, flow.AliveZombies);
            Assert.AreEqual(2, flow.RemainingEnemies);

            flow.NotifyZombieDied();
            Assert.AreEqual(RoundPhase.Combat, flow.Phase, "round waits for the external boss");
            Assert.AreEqual(1, flow.AliveZombies);
            flow.NotifyZombieDied();
            Assert.AreEqual(RoundPhase.Intermission, flow.Phase, "round clears once everything is dead");
        }

        [Test]
        public void View_DerivesAreaAndSpawnPoint_FromTriggerColliderAndChild()
        {
            var zoneGo = new GameObject("BossSpawnZoneTest");
            var spawnGo = new GameObject("SpawnPointTest");
            var barrierGo = new GameObject("BarrierTest");
            try
            {
                zoneGo.transform.position = new Vector3(72.5f, -37.5f, 0f);
                var box = zoneGo.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(31f, 5f);
                spawnGo.transform.SetParent(zoneGo.transform, false);
                spawnGo.transform.localPosition = new Vector3(-1f, -11f, 0f);
                barrierGo.transform.SetParent(zoneGo.transform, false);
                barrierGo.transform.localPosition = new Vector3(0f, 3f, 0f);
                var barrierBox = barrierGo.AddComponent<BoxCollider2D>();
                barrierBox.isTrigger = true;
                barrierBox.size = new Vector2(4f, 1f);
                var view = zoneGo.AddComponent<BossSpawnZoneView>();

                var serialized = new SerializedObject(view);
                serialized.FindProperty("zoneCollider").objectReferenceValue = box;
                serialized.FindProperty("spawnPoint").objectReferenceValue = spawnGo.transform;
                serialized.FindProperty("barrierCollider").objectReferenceValue = barrierBox;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Physics2D.SyncTransforms();

                Rect area;
                Assert.IsTrue(view.TryGetArea(out area), "trigger collider bounds define the zone area");
                Assert.AreEqual(57f, area.xMin, 0.001f);
                Assert.AreEqual(88f, area.xMax, 0.001f);
                Assert.AreEqual(-40f, area.yMin, 0.001f);
                Assert.AreEqual(-35f, area.yMax, 0.001f);
                Assert.AreEqual(new Vector2(71.5f, -48.5f), view.SpawnPosition);
                Assert.AreEqual("zombie.boss", view.BossTypeId);
                Rect barrierArea;
                Assert.IsTrue(view.TryGetBarrierArea(out barrierArea), "barrier marker collider defines the corridor-mouth wall");
                Assert.AreEqual(70.5f, barrierArea.xMin, 0.001f);
                Assert.AreEqual(74.5f, barrierArea.xMax, 0.001f);
                Assert.AreEqual(-35f, barrierArea.yMin, 0.001f);
                Assert.AreEqual(-34f, barrierArea.yMax, 0.001f);

                BossSpawnZoneLogic logic = view.CreateLogic();
                Assert.IsNotNull(logic);
                Assert.IsFalse(logic.TryTrigger(view.SpawnPosition), "the boss spawns behind the trigger band, outside the area");
                Assert.IsTrue(logic.TryTrigger(new Vector2(72f, -36f)), "walking into the room band triggers the zone");
            }
            finally
            {
                Object.DestroyImmediate(barrierGo);
                Object.DestroyImmediate(spawnGo);
                Object.DestroyImmediate(zoneGo);
            }
        }
    }
}
