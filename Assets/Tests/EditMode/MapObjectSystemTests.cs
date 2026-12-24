// @trace DR-98 DR-100 DR-106 DR-107 DR-108 DR-110 DR-113 SYS-05 SYS-07
namespace ZombieDoomsday.EditModeTests
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Core.Events;
    using ZombieDoomsday.Gameplay.Boards;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Map;
    using ZombieDoomsday.Gameplay.Navigation;

    public sealed class MapObjectSystemTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] != null)
                {
                    Object.DestroyImmediate(spawned[i]);
                }
            }

            spawned.Clear();
        }

        private DoorView MakeDoor(string id, string label, int openRound, Vector2 center, Vector2Int size, bool withCollider = true)
        {
            var go = new GameObject("Door_" + id);
            spawned.Add(go);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            BoxCollider2D collider = null;
            if (withCollider)
            {
                collider = go.AddComponent<BoxCollider2D>();
                collider.size = new Vector2(size.x, size.y);
            }

            var view = go.AddComponent<DoorView>();
            view.Configure(id, label, openRound, null, collider, null, null);
            return view;
        }

        private SpawnHatchView MakeHatch(string id, DoorView linkedDoor, Vector2Int exitCell, int maxBoards = 6)
        {
            var go = new GameObject("SpawnHatch_" + id);
            spawned.Add(go);
            go.transform.position = new Vector3(exitCell.x + 0.5f, exitCell.y + 0.5f, 0f);
            var blockerGo = new GameObject("BoardBlocker");
            blockerGo.transform.SetParent(go.transform, false);
            var blocker = blockerGo.AddComponent<BoxCollider2D>();
            blocker.size = new Vector2(1f, 1f);
            var view = go.AddComponent<SpawnHatchView>();
            view.Configure(id, linkedDoor, maxBoards, 2.5f, 1.5f, 10, null, null, blocker, null, null, 1.7f);
            return view;
        }

        private static NavigationGrid MakeNav(bool blockDoorCells)
        {
            const int width = 48;
            const int height = 16;
            var walkable = new bool[width * height];
            for (int i = 0; i < walkable.Length; i++)
            {
                walkable[i] = true;
            }

            var nav = new NavigationGrid(width, height, -16, -8, walkable);
            if (blockDoorCells)
            {
                nav.SetWalkable(28, 7, false);
                nav.SetWalkable(28, 8, false);
                nav.SetWalkable(28, 9, false);
                nav.SetWalkable(28, 10, false);
                nav.SetWalkable(3, 10, false);
                nav.SetWalkable(45, 10, false);
            }

            return nav;
        }

        private static MapObjectSystem Discovered(out List<DoorView> doors, out List<SpawnHatchView> hatches)
        {
            var system = new MapObjectSystem();
            string error;
            Assert.IsTrue(system.Discover(null, null, out error), error);
            doors = new List<DoorView>(system.DoorViews);
            hatches = new List<SpawnHatchView>(system.HatchViews);
            return system;
        }

        [Test]
        public void Discover_DerivesCellsFromObjects_AndLinksHatchToDoorObject()
        {
            DoorView door = MakeDoor("door1", "Door1", 2, new Vector2(12.5f, 0f), new Vector2Int(1, 2));
            MakeHatch("hatch_a_1", null, new Vector2Int(-13, 2));
            MakeHatch("hatch_b_1", door, new Vector2Int(29, 2));

            List<DoorView> doors;
            List<SpawnHatchView> hatches;
            MapObjectSystem system = Discovered(out doors, out hatches);
            Assert.AreEqual(1, system.DoorCount);
            Assert.AreEqual(2, system.HatchCount);
            Assert.AreEqual(1, doors.Count);
            Assert.AreEqual(2, hatches.Count);
            Assert.AreEqual("hatch_a_1", hatches[0].HatchId, "hatches are ordered by id");
            Assert.AreEqual("hatch_b_1", hatches[1].HatchId);
            Assert.AreEqual(2, door.OpenRound, "Open Round comes from the door object / Door Panel");

            var wallet = new EconomyWallet();
            var rewards = new RewardService(wallet);
            var bus = new EventBus();
            NavigationGrid nav = MakeNav(false);
            system.BeginSession(nav, rewards, bus);

            Assert.AreEqual(2, system.HatchDefinitions.Length);
            HatchDefinition hatchA = system.HatchDefinitions[0];
            HatchDefinition hatchB = system.HatchDefinitions[1];
            Assert.AreEqual("hatch_a_1", hatchA.Id);
            Assert.AreEqual("", hatchA.UnlockedByDoorId, "no linked door object = available from round 1");
            Assert.AreEqual(new Vector2Int(3, 10), hatchA.ExitCell, "world (-13,2) with origin (-16,-8) -> grid (3,10)");
            Assert.AreEqual(-14.5f, hatchA.SpawnPosition.x, 0.0001f, "spawn derived from the hatch object: 2 cells outward");
            Assert.AreEqual(2.5f, hatchA.SpawnPosition.y, 0.0001f);
            Assert.AreEqual(-13.8f, hatchA.TearPosition.x, 0.0001f, "tear spot 1.3 cells outward");
            Assert.AreEqual("door1", hatchB.UnlockedByDoorId, "hatch links to the door object through Linked Door");
            Assert.AreEqual(new Vector2Int(45, 10), hatchB.ExitCell, "world (29,2) -> grid (45,10)");
            Assert.AreEqual(31.5f, hatchB.SpawnPosition.x, 0.0001f);

            Assert.IsTrue(system.IsHatchUnlocked("hatch_a_1"), "unlinked hatch is available from round 1");
            Assert.IsFalse(system.IsHatchUnlocked("hatch_b_1"), "hatch linked to a closed door waits for it");
            Assert.IsFalse(system.IsDoorOpen("door1"), "doors always start closed");
            Assert.AreEqual(6, system.GetHatchBoards("hatch_a_1"));
        }

        [Test]
        public void RoundStart_OpensDueDoor_DisablesCollider_OpensNavCells_UnlocksHatch_WithoutGold()
        {
            DoorView door = MakeDoor("door1", "Door1", 2, new Vector2(12.5f, 0f), new Vector2Int(1, 2));
            MakeHatch("hatch_b_1", door, new Vector2Int(29, 2));

            List<DoorView> doors;
            List<SpawnHatchView> hatches;
            MapObjectSystem system = Discovered(out doors, out hatches);

            var wallet = new EconomyWallet();
            var rewards = new RewardService(wallet);
            var bus = new EventBus();
            int doorOpenedEvents = 0;
            int hatchUnlockedEvents = 0;
            bus.Subscribe<DoorOpened>(e => doorOpenedEvents++);
            bus.Subscribe<HatchUnlocked>(e => hatchUnlockedEvents++);

            NavigationGrid nav = MakeNav(true);
            system.BeginSession(nav, rewards, bus);

            BoxCollider2D blocker = door.BlockingCollider as BoxCollider2D;
            Assert.IsNotNull(blocker);
            Assert.IsTrue(blocker.enabled, "closed door blocks through its own collider");
            Assert.IsFalse(nav.IsWalkable(28, 7));
            Assert.IsFalse(nav.IsWalkable(28, 8));

            // Automatic doors never prompt or take gold.
            Assert.AreEqual(InteractionPromptKind.None, door.GetPrompt().Kind, "round door offers no purchase prompt");
            Assert.IsFalse(door.Interact("open:1").IsSuccess, "round door cannot be bought open by interaction");
            Assert.IsFalse(system.IsDoorOpen("door1"));

            Assert.AreEqual(0, system.NotifyRoundStarted(1), "round before Open Round keeps the door closed");
            Assert.IsFalse(system.IsDoorOpen("door1"));
            Assert.IsTrue(blocker.enabled);
            Assert.IsFalse(nav.IsWalkable(28, 7));
            Assert.IsFalse(system.IsHatchUnlocked("hatch_b_1"));
            Assert.AreEqual(0, doorOpenedEvents);

            Assert.AreEqual(1, system.NotifyRoundStarted(2), "Open Round 2 opens when round 2 starts");
            Assert.IsTrue(system.IsDoorOpen("door1"));
            Assert.IsFalse(blocker.enabled, "opening the door removes the blocking volume directly");
            Assert.IsTrue(nav.IsWalkable(28, 7), "door cell becomes walkable");
            Assert.IsTrue(nav.IsWalkable(28, 8), "door cell becomes walkable");
            Assert.IsTrue(system.IsHatchUnlocked("hatch_b_1"), "linked hatch unlocks when the door opens");
            Assert.AreEqual(1, doorOpenedEvents);
            Assert.AreEqual(1, hatchUnlockedEvents);
            Assert.AreEqual(0, wallet.Gold, "automatic door never charges gold");
            Assert.AreEqual(0, wallet.Score, "automatic door never touches score");

            Assert.AreEqual(0, system.NotifyRoundStarted(3), "already open door never fires again");
            Assert.AreEqual(1, doorOpenedEvents);
            Assert.AreEqual(1, hatchUnlockedEvents);

            system.EndSession();
            Assert.IsTrue(blocker.enabled, "ending the session restores the blocking collider");
            Assert.IsFalse(system.IsDoorOpen("door1"));
            Assert.IsFalse(system.IsHatchUnlocked("hatch_b_1"));
        }

        [Test]
        public void RoundStart_ReadsLatestOpenRoundFromDoorPanel_EachRound()
        {
            MakeDoor("door_a", "Door A", 1, new Vector2(12.5f, 0f), new Vector2Int(1, 2));
            DoorView second = MakeDoor("door_b", "Door B", 4, new Vector2(12.5f, 2f), new Vector2Int(1, 2));

            List<DoorView> doors;
            List<SpawnHatchView> hatches;
            MapObjectSystem system = Discovered(out doors, out hatches);

            var rewards = new RewardService(new EconomyWallet());
            var bus = new EventBus();
            NavigationGrid nav = MakeNav(true);
            system.BeginSession(nav, rewards, bus);

            Assert.AreEqual(1, system.NotifyRoundStarted(1), "only the door configured for round 1 opens");
            Assert.IsTrue(system.IsDoorOpen("door_a"));
            Assert.IsFalse(system.IsDoorOpen("door_b"));
            Assert.IsTrue(nav.IsWalkable(28, 7) && nav.IsWalkable(28, 8), "door_a cells open");
            Assert.IsFalse(nav.IsWalkable(28, 9), "door_b cells still blocked");

            // Door Panel edit while playing: change door_b's Open Round from 4 to 2.
            var serialized = new SerializedObject(second);
            serialized.FindProperty("openRound").intValue = 2;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual(1, system.NotifyRoundStarted(2), "door_b picks up the edited Open Round 2");
            Assert.IsTrue(system.IsDoorOpen("door_b"));
            Assert.IsTrue(nav.IsWalkable(28, 9), "door_b cells open");
            Assert.IsTrue(nav.IsWalkable(28, 10));
            Assert.AreEqual(0, system.NotifyRoundStarted(3), "both doors are already open");
        }

        [Test]
        public void TornHatch_OpensExitCell_AndRepairTogglesItBack()
        {
            MakeHatch("hatch_a_1", null, new Vector2Int(-13, 2));

            List<DoorView> doors;
            List<SpawnHatchView> hatches;
            MapObjectSystem system = Discovered(out doors, out hatches);

            var rewards = new RewardService(new EconomyWallet());
            var bus = new EventBus();
            NavigationGrid nav = MakeNav(true);
            system.BeginSession(nav, rewards, bus);

            HatchBoardRuntime runtime;
            Assert.IsTrue(system.TryGetHatchRuntime("hatch_a_1", out runtime));
            Assert.IsFalse(nav.IsWalkable(3, 10), "boarded hatch exit cell starts blocked");

            int planksFallen = 0;
            for (int i = 0; i < runtime.MaxBoards; i++)
            {
                if (runtime.AddTear(runtime.Definition.TearSecondsPerPlank))
                {
                    planksFallen++;
                }
            }

            Assert.AreEqual(runtime.MaxBoards, planksFallen, "boards fall one plank per tear interval");
            Assert.IsTrue(runtime.IsOpen);
            Assert.IsTrue(nav.IsWalkable(3, 10), "torn-open hatch exit cell becomes walkable");

            Assert.IsTrue(runtime.RepairTick(runtime.Definition.RepairSecondsPerPlank), "player repairs one plank");
            Assert.IsFalse(runtime.IsOpen);
            Assert.IsFalse(nav.IsWalkable(3, 10), "repaired hatch exit cell is blocked again");
            Assert.AreEqual(1, runtime.Boards);
        }

        [Test]
        public void Discovery_RejectsDuplicateIds_AndDoorWithoutCollider()
        {
            MakeDoor("door1", "Door1", 2, new Vector2(12.5f, 0f), new Vector2Int(1, 2));
            MakeDoor("door1", "Door1b", 2, new Vector2(12.5f, 2f), new Vector2Int(1, 2));

            var duplicate = new MapObjectSystem();
            string error;
            Assert.IsFalse(duplicate.Discover(null, null, out error));
            StringAssert.Contains("duplicate door id", error);

            TearDown();
            MakeDoor("door_no_collider", "NoCollider", 2, new Vector2(0.5f, 0.5f), new Vector2Int(1, 1), false);
            var noCollider = new MapObjectSystem();
            Assert.IsFalse(noCollider.Discover(null, null, out error));
            StringAssert.Contains("no blocking Collider2D", error);
        }

        [Test]
        public void Discovery_RejectsDoorWithOpenRoundBelowOne()
        {
            DoorView door = MakeDoor("door_bad", "Bad Door", 2, new Vector2(12.5f, 0f), new Vector2Int(1, 2));
            var serialized = new SerializedObject(door);
            serialized.FindProperty("openRound").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var system = new MapObjectSystem();
            string error;
            Assert.IsFalse(system.Discover(null, null, out error));
            StringAssert.Contains("Open Round", error);
        }

        [Test]
        public void HatchOutsideNavigationGrid_StaysLockedAndNeverSpawns()
        {
            MakeHatch("hatch_far", null, new Vector2Int(7, -15));

            List<DoorView> doors;
            List<SpawnHatchView> hatches;
            MapObjectSystem system = Discovered(out doors, out hatches);

            var rewards = new RewardService(new EconomyWallet());
            var bus = new EventBus();
            NavigationGrid nav = MakeNav(false);
            system.BeginSession(nav, rewards, bus);

            Assert.IsFalse(system.IsHatchUnlocked("hatch_far"), "out-of-grid hatch is never eligible");
        }

        [Test]
        public void SpawnPointChild_OverridesSpawnPosition_AndTearSide()
        {
            SpawnHatchView hatch = MakeHatch("hatch_a_1", null, new Vector2Int(-13, 2));
            var markerGo = new GameObject("SpawnPoint");
            spawned.Add(markerGo);
            markerGo.transform.SetParent(hatch.transform, false);
            markerGo.transform.position = new Vector3(-12.5f, 5.5f, 0f);
            var serialized = new SerializedObject(hatch);
            serialized.FindProperty("spawnPoint").objectReferenceValue = markerGo.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            List<DoorView> doors;
            List<SpawnHatchView> hatches;
            MapObjectSystem system = Discovered(out doors, out hatches);

            var rewards = new RewardService(new EconomyWallet());
            var bus = new EventBus();
            NavigationGrid nav = MakeNav(false);
            system.BeginSession(nav, rewards, bus);

            HatchDefinition definition = system.HatchDefinitions[0];
            Assert.AreEqual(-12.5f, definition.SpawnPosition.x, 0.0001f, "spawn follows the SpawnPoint child");
            Assert.AreEqual(5.5f, definition.SpawnPosition.y, 0.0001f);
            Assert.AreEqual(-12.5f, definition.TearPosition.x, 0.0001f, "tear spot stays on the exit-cell axis toward the spawn side");
            Assert.AreEqual(3.8f, definition.TearPosition.y, 0.0001f, "tear spot is 1.3 cells from the exit centre toward the spawn marker");
        }
    }
}
