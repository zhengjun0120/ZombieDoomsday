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

        private DoorView MakeDoor(string id, string label, int price, Vector2 center, Vector2Int size, bool withCollider = true, DoorOpeningMode mode = DoorOpeningMode.Paid, int openRound = 3)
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
            view.Configure(id, label, price, null, collider, null, null, mode, openRound);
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
            DoorView door = MakeDoor("door1", "Door1", 100, new Vector2(12.5f, 0f), new Vector2Int(1, 2));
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

            var wallet = new EconomyWallet();
            var transactions = new TransactionService(wallet);
            var rewards = new RewardService(wallet);
            var bus = new EventBus();
            NavigationGrid nav = MakeNav(false);
            system.BeginSession(nav, transactions, wallet, rewards, bus);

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
            Assert.IsFalse(system.IsDoorOpen("door1"));
            Assert.AreEqual(6, system.GetHatchBoards("hatch_a_1"));
        }

        [Test]
        public void OpeningDoor_DisablesBlockingCollider_OpensNavCells_AndUnlocksLinkedHatch()
        {
            DoorView door = MakeDoor("door1", "Door1", 100, new Vector2(12.5f, 0f), new Vector2Int(1, 2));
            MakeHatch("hatch_b_1", door, new Vector2Int(29, 2));

            List<DoorView> doors;
            List<SpawnHatchView> hatches;
            MapObjectSystem system = Discovered(out doors, out hatches);

            var wallet = new EconomyWallet();
            wallet.Grant(1000);
            var transactions = new TransactionService(wallet);
            var rewards = new RewardService(wallet);
            var bus = new EventBus();
            int doorOpenedEvents = 0;
            int hatchUnlockedEvents = 0;
            bus.Subscribe<DoorOpened>(e => doorOpenedEvents++);
            bus.Subscribe<HatchUnlocked>(e => hatchUnlockedEvents++);

            NavigationGrid nav = MakeNav(true);
            system.BeginSession(nav, transactions, wallet, rewards, bus);

            BoxCollider2D blocker = door.BlockingCollider as BoxCollider2D;
            Assert.IsNotNull(blocker);
            Assert.IsTrue(blocker.enabled, "closed door blocks through its own collider");
            Assert.IsFalse(nav.IsWalkable(28, 7));
            Assert.IsFalse(nav.IsWalkable(28, 8));

            InteractionPrompt prompt = door.GetPrompt();
            Assert.AreEqual(InteractionPromptKind.OpenDoor, prompt.Kind);
            Assert.AreEqual("Door1", prompt.Label, "label comes from the door object");
            Assert.AreEqual(100, prompt.Cost, "price comes from the door object");

            TransactionOutcome outcome = door.Interact("open:1");
            Assert.IsTrue(outcome.IsSuccess, "gold payment succeeds");
            Assert.AreEqual(900, wallet.Gold);
            Assert.AreEqual(1000, wallet.Score, "score is never reduced by spending");

            Assert.IsTrue(system.IsDoorOpen("door1"));
            Assert.IsFalse(blocker.enabled, "opening the door removes the blocking volume directly");
            Assert.IsTrue(nav.IsWalkable(28, 7), "door cell becomes walkable");
            Assert.IsTrue(nav.IsWalkable(28, 8), "door cell becomes walkable");
            Assert.IsTrue(system.IsHatchUnlocked("hatch_b_1"), "linked hatch unlocks when the door opens");
            Assert.AreEqual(1, doorOpenedEvents);
            Assert.AreEqual(1, hatchUnlockedEvents);
            Assert.AreEqual(InteractionPromptKind.None, door.GetPrompt().Kind, "opened door offers no prompt");

            system.EndSession();
            Assert.IsTrue(blocker.enabled, "ending the session restores the blocking collider");
            Assert.IsFalse(system.IsDoorOpen("door1"));
            Assert.IsFalse(system.IsHatchUnlocked("hatch_b_1"));
        }

        [Test]
        public void TornHatch_OpensExitCell_AndRepairTogglesItBack()
        {
            MakeHatch("hatch_a_1", null, new Vector2Int(-13, 2));

            List<DoorView> doors;
            List<SpawnHatchView> hatches;
            MapObjectSystem system = Discovered(out doors, out hatches);

            var wallet = new EconomyWallet();
            var transactions = new TransactionService(wallet);
            var rewards = new RewardService(wallet);
            var bus = new EventBus();
            NavigationGrid nav = MakeNav(true);
            system.BeginSession(nav, transactions, wallet, rewards, bus);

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
            MakeDoor("door1", "Door1", 100, new Vector2(12.5f, 0f), new Vector2Int(1, 2));
            MakeDoor("door1", "Door1b", 100, new Vector2(12.5f, 2f), new Vector2Int(1, 2));

            var duplicate = new MapObjectSystem();
            string error;
            Assert.IsFalse(duplicate.Discover(null, null, out error));
            StringAssert.Contains("duplicate door id", error);

            TearDown();
            MakeDoor("door_no_collider", "NoCollider", 100, new Vector2(0.5f, 0.5f), new Vector2Int(1, 1), false);
            var noCollider = new MapObjectSystem();
            Assert.IsFalse(noCollider.Discover(null, null, out error));
            StringAssert.Contains("no blocking Collider2D", error);
        }

        [Test]
        public void HatchOutsideNavigationGrid_StaysLockedAndNeverSpawns()
        {
            MakeHatch("hatch_far", null, new Vector2Int(7, -15));

            List<DoorView> doors;
            List<SpawnHatchView> hatches;
            MapObjectSystem system = Discovered(out doors, out hatches);

            var wallet = new EconomyWallet();
            var transactions = new TransactionService(wallet);
            var rewards = new RewardService(wallet);
            var bus = new EventBus();
            NavigationGrid nav = MakeNav(false);
            system.BeginSession(nav, transactions, wallet, rewards, bus);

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

            var wallet = new EconomyWallet();
            var transactions = new TransactionService(wallet);
            var rewards = new RewardService(wallet);
            var bus = new EventBus();
            NavigationGrid nav = MakeNav(false);
            system.BeginSession(nav, transactions, wallet, rewards, bus);

            HatchDefinition definition = system.HatchDefinitions[0];
            Assert.AreEqual(-12.5f, definition.SpawnPosition.x, 0.0001f, "spawn follows the SpawnPoint child");
            Assert.AreEqual(5.5f, definition.SpawnPosition.y, 0.0001f);
            Assert.AreEqual(-12.5f, definition.TearPosition.x, 0.0001f, "tear spot stays on the exit-cell axis toward the spawn side");
            Assert.AreEqual(3.8f, definition.TearPosition.y, 0.0001f, "tear spot is 1.3 cells from the exit centre toward the spawn marker");
        }

        [Test]
        public void FixedRoundDoor_OpensWhenItsRoundStarts_UnlocksHatch_AndNeverChargesGold()
        {
            DoorView door = MakeDoor(
                "door3",
                "Door3",
                500,
                new Vector2(12.5f, 0f),
                new Vector2Int(1, 2),
                true,
                DoorOpeningMode.FixedRound,
                3);
            MakeHatch("hatch_d_1", door, new Vector2Int(29, 2));

            List<DoorView> doors;
            List<SpawnHatchView> hatches;
            MapObjectSystem system = Discovered(out doors, out hatches);
            Assert.AreEqual(DoorOpeningMode.FixedRound, doors[0].OpeningMode);
            Assert.AreEqual(3, doors[0].OpenRound);

            var wallet = new EconomyWallet();
            wallet.Grant(1000);
            var transactions = new TransactionService(wallet);
            var rewards = new RewardService(wallet);
            var bus = new EventBus();
            int doorOpenedEvents = 0;
            bus.Subscribe<DoorOpened>(e => doorOpenedEvents++);

            NavigationGrid nav = MakeNav(true);
            system.BeginSession(nav, transactions, wallet, rewards, bus);

            BoxCollider2D blocker = door.BlockingCollider as BoxCollider2D;
            Assert.IsNotNull(blocker);
            Assert.IsTrue(blocker.enabled, "special door starts closed and blocks");
            Assert.IsFalse(system.IsDoorOpen("door3"));
            Assert.AreEqual(3, system.NextFixedDoorOpenRound, "pending special door round is exposed to the HUD");
            Assert.IsFalse(system.IsHatchUnlocked("hatch_d_1"), "linked hatch waits for the special door");
            Assert.AreEqual(InteractionPromptKind.None, door.GetPrompt().Kind, "special doors never show a purchase prompt");
            Assert.AreEqual(
                float.PositiveInfinity,
                door.DistanceSquared(new Vector2(12.5f, 0f)),
                "special doors are ignored by interaction targeting");

            TransactionOutcome refused = door.Interact("open:1");
            Assert.IsFalse(refused.IsSuccess, "special doors cannot be bought open");
            Assert.AreEqual(1000, wallet.Gold);

            Assert.AreEqual(0, system.NotifyRoundStarted(1));
            Assert.AreEqual(0, system.NotifyRoundStarted(2));
            Assert.IsFalse(system.IsDoorOpen("door3"), "stays closed before its Open Round");

            Assert.AreEqual(1, system.NotifyRoundStarted(3), "opens when round 3 starts");
            Assert.IsTrue(system.IsDoorOpen("door3"));
            Assert.AreEqual(0, system.NextFixedDoorOpenRound, "no special door is pending once it opened");
            Assert.IsFalse(blocker.enabled, "opening the special door removes the blocking volume");
            Assert.IsTrue(nav.IsWalkable(28, 7), "door cells become walkable");
            Assert.IsTrue(nav.IsWalkable(28, 8));
            Assert.IsTrue(system.IsHatchUnlocked("hatch_d_1"), "linked hatch unlocks when the special door opens");
            Assert.AreEqual(1, doorOpenedEvents);
            Assert.AreEqual(1000, wallet.Gold, "fixed-round opening is free");
            Assert.AreEqual(1000, wallet.Score);

            Assert.AreEqual(0, system.NotifyRoundStarted(4), "an open door is not reopened on later rounds");
            Assert.AreEqual(1, doorOpenedEvents);

            system.EndSession();
            Assert.IsTrue(blocker.enabled, "ending the session restores the blocking collider");
            Assert.IsFalse(system.IsDoorOpen("door3"));
            Assert.IsFalse(system.IsHatchUnlocked("hatch_d_1"));
        }
    }
}
