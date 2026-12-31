// @trace DR-98 DR-99 DR-100 DR-106 DR-107 DR-108 DR-110 DR-113 DR-114 DR-127 SYS-05 SYS-07
namespace ZombieDoomsday.Gameplay.Map
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using ZombieDoomsday.Core.Diagnostics;
    using ZombieDoomsday.Core.Events;
    using ZombieDoomsday.Gameplay.Boards;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Navigation;

    /// <summary>
    /// Object system for doors and spawn hatches. Both live as ordinary scene objects
    /// (DoorView / SpawnHatchView with their own collider, sprites and tuning fields);
    /// this system discovers them once at startup, derives their world/grid cells from the
    /// object geometry itself (door blocking-collider bounds, hatch transform cell), creates
    /// the per-session rule objects (DoorLogic / HatchBoardRuntime), binds the views, and
    /// keeps the navigation grid and door→hatch unlock links in sync:
    /// - door opened (paid or FixedRound/automatic at round start): its blocking collider is
    ///   disabled by the view and its cells become walkable here; hatches whose LinkedDoor is
    ///   that door become spawn-eligible next round;
    /// - round N starts (NotifyRoundStarted): closed FixedRound (special) doors whose Open
    ///   Round is due open automatically, charging no gold and unlocking their linked hatches;
    /// - hatch boards reach zero: its exit cell becomes walkable; repaired boards block it again.
    /// No world coordinates are authored in any config asset.
    /// </summary>
    public sealed class MapObjectSystem
    {
        private sealed class DoorRecord
        {
            public DoorView View;
            public string Id;
            public Vector2Int[] WorldCells;
            public Vector2Int[] GridCells;
            public DoorLogic Logic;
        }

        private sealed class HatchRecord
        {
            public SpawnHatchView View;
            public string Id;
            public int MaxBoards;
            public float TearSecondsPerPlank;
            public float RepairSecondsPerPlank;
            public int RepairScore;
            public float InteractionRadius;
            public DoorRecord LinkedDoor;
            public Vector2Int ExitWorldCell;
            public Vector2Int Outward;
            public Vector2 SpawnPosition;
            public Vector2 TearPosition;
            public Vector2Int ExitGridCell;
            public bool Valid;
            public bool Unlocked;
            public HatchDefinition Definition;
            public HatchBoardRuntime Runtime;
        }

        private readonly List<DoorRecord> doorRecords = new List<DoorRecord>();
        private readonly List<HatchRecord> hatchRecords = new List<HatchRecord>();
        private readonly Dictionary<string, DoorRecord> doorsById = new Dictionary<string, DoorRecord>();
        private readonly Dictionary<string, HatchRecord> hatchesById = new Dictionary<string, HatchRecord>();
        private readonly List<DoorView> doorViews = new List<DoorView>();
        private readonly List<SpawnHatchView> hatchViews = new List<SpawnHatchView>();
        private readonly HashSet<string> unlockedHatchIds = new HashSet<string>();
        private HatchDefinition[] hatchDefinitions = new HatchDefinition[0];

        private NavigationGrid navigation;
        private IEventBus bus;

        public IReadOnlyList<DoorView> DoorViews => doorViews;
        public IReadOnlyList<SpawnHatchView> HatchViews => hatchViews;
        public HatchDefinition[] HatchDefinitions => hatchDefinitions;
        public ICollection<string> UnlockedHatchIds => unlockedHatchIds;
        public int DoorCount => doorRecords.Count;
        public int HatchCount => hatchRecords.Count;

        /// <summary>
        /// Earliest Open Round among FixedRound (special) doors that are still closed; 0 when
        /// no such door is pending. Lets the HUD announce the final challenge before the round
        /// in which the special door opens automatically.
        /// </summary>
        public int NextFixedDoorOpenRound
        {
            get
            {
                int next = 0;
                for (int i = 0; i < doorRecords.Count; i++)
                {
                    DoorLogic logic = doorRecords[i].Logic;
                    if (logic == null || logic.IsPaid || logic.IsOpen)
                    {
                        continue;
                    }

                    if (next == 0 || logic.OpenRound < next)
                    {
                        next = logic.OpenRound;
                    }
                }

                return next;
            }
        }

        // ---------------------------------------------------------------- discovery

        /// <summary>
        /// Finds every active DoorView / SpawnHatchView in the active scene (outside the
        /// runtime-generated root), validates ids, derives door cells from each door's
        /// blocking collider bounds and hatch exit cells from each hatch transform, and
        /// resolves hatch→door links through the Linked Door object reference.
        /// </summary>
        public bool Discover(MapSceneTiles tiles, Transform excludeRoot, out string error)
        {
            error = null;
            ClearRecords();

            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                error = "no active scene";
                return false;
            }

            var foundDoors = new List<DoorView>();
            var foundHatches = new List<SpawnHatchView>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject rootGo = roots[i];
                if (rootGo == null)
                {
                    continue;
                }

                if (excludeRoot != null && (rootGo == excludeRoot.gameObject || rootGo.transform.IsChildOf(excludeRoot)))
                {
                    continue;
                }

                foundDoors.AddRange(rootGo.GetComponentsInChildren<DoorView>(false));
                foundHatches.AddRange(rootGo.GetComponentsInChildren<SpawnHatchView>(false));
            }

            foundDoors.Sort((a, b) => string.CompareOrdinal(a.DoorId ?? string.Empty, b.DoorId ?? string.Empty));
            foundHatches.Sort((a, b) => string.CompareOrdinal(a.HatchId ?? string.Empty, b.HatchId ?? string.Empty));

            var doorByView = new Dictionary<DoorView, DoorRecord>();
            for (int i = 0; i < foundDoors.Count; i++)
            {
                DoorView view = foundDoors[i];
                string id = view.DoorId ?? string.Empty;
                if (string.IsNullOrEmpty(id))
                {
                    error = "door object '" + view.name + "' has an empty Door Id";
                    return false;
                }

                if (doorsById.ContainsKey(id))
                {
                    error = "duplicate door id '" + id + "' (objects '" + doorsById[id].View.name + "' and '" + view.name + "')";
                    return false;
                }

                if (view.OpeningMode == DoorOpeningMode.Paid && view.Price < 1)
                {
                    error = "door '" + id + "' must have a positive price";
                    return false;
                }

                if (view.OpeningMode == DoorOpeningMode.FixedRound && view.OpenRound < 1)
                {
                    error = "door '" + id + "' must have an Open Round of at least 1";
                    return false;
                }

                Collider2D blockingCollider = view.BlockingCollider;
                if (blockingCollider == null)
                {
                    error = "door '" + id + "' has no blocking Collider2D";
                    return false;
                }

                Vector2Int[] cells;
                string cellError;
                Bounds worldBounds = blockingCollider.bounds;
                var boundsRect = new Rect(worldBounds.min.x, worldBounds.min.y, worldBounds.size.x, worldBounds.size.y);
                if (!MapLayout.TryGetDoorCells(boundsRect, out cells, out cellError))
                {
                    Vector3 pos = view.transform.position;
                    Vector2Int fallback = new Vector2Int(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y));
                    cells = new[] { fallback };
                    GameLog.Warning(
                        GameLog.Config,
                        "door '" + id + "': " + cellError + "; falling back to transform cell (" + fallback.x + "," + fallback.y + ")");
                }

                var record = new DoorRecord
                {
                    View = view,
                    Id = id,
                    WorldCells = cells
                };
                doorRecords.Add(record);
                doorsById[id] = record;
                doorByView[view] = record;
                doorViews.Add(view);
            }

            for (int i = 0; i < foundHatches.Count; i++)
            {
                SpawnHatchView view = foundHatches[i];
                string id = view.HatchId ?? string.Empty;
                if (string.IsNullOrEmpty(id))
                {
                    error = "spawn hatch object '" + view.name + "' has an empty Hatch Id";
                    return false;
                }

                if (hatchesById.ContainsKey(id))
                {
                    error = "duplicate hatch id '" + id + "' (objects '" + hatchesById[id].View.name + "' and '" + view.name + "')";
                    return false;
                }

                if (view.MaxBoards < 0)
                {
                    error = "hatch '" + id + "' has negative Max Boards";
                    return false;
                }

                Vector3 pos = view.transform.position;
                var exitWorld = new Vector2Int(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y));
                Vector2Int outward = tiles != null && tiles.Valid
                    ? tiles.ResolveHatchOutward(exitWorld)
                    : FallbackOutward(exitWorld);

                // A SpawnPoint child marker overrides where zombies appear and (by its
                // direction from the exit cell) which side they approach and tear from.
                Vector2 spawnPosition = MapLayout.DefaultHatchSpawn(exitWorld, outward);
                Vector2 tearPosition = MapLayout.DefaultHatchTear(exitWorld, outward);
                Vector2? markerPosition = view.SpawnPointWorldPosition;
                if (markerPosition.HasValue)
                {
                    spawnPosition = markerPosition.Value;
                    Vector2 fromExit = spawnPosition - MapLayout.HatchCellCenter(exitWorld);
                    if (fromExit.sqrMagnitude > 0.0001f)
                    {
                        outward = Mathf.Abs(fromExit.x) >= Mathf.Abs(fromExit.y)
                            ? new Vector2Int(fromExit.x >= 0f ? 1 : -1, 0)
                            : new Vector2Int(0, fromExit.y >= 0f ? 1 : -1);
                        tearPosition = MapLayout.DefaultHatchTear(exitWorld, outward);
                    }

                    if (tiles != null && tiles.Valid)
                    {
                        int spawnCellX = Mathf.FloorToInt(spawnPosition.x);
                        int spawnCellY = Mathf.FloorToInt(spawnPosition.y);
                        if (!tiles.IsOpenFloor(spawnCellX, spawnCellY))
                        {
                            GameLog.Warning(
                                GameLog.Config,
                                "hatch '" + id + "' SpawnPoint cell (" + spawnCellX + "," + spawnCellY + ") is not open floor (floor=" + tiles.HasFloor(spawnCellX, spawnCellY) + " wall=" + tiles.HasWall(spawnCellX, spawnCellY) + "); zombies start there and walk to the nearest walkable cell");
                        }
                    }
                }

                DoorRecord linkedDoor = null;
                DoorView linkedView = view.LinkedDoor;
                if (linkedView != null && !doorByView.TryGetValue(linkedView, out linkedDoor))
                {
                    GameLog.Warning(
                        GameLog.Config,
                        "hatch '" + id + "' links door object '" + linkedView.name + "' which is not an active scene door; treating the hatch as available from round 1");
                    linkedDoor = null;
                }

                var record = new HatchRecord
                {
                    View = view,
                    Id = id,
                    MaxBoards = view.MaxBoards,
                    TearSecondsPerPlank = view.TearSecondsPerPlank,
                    RepairSecondsPerPlank = view.RepairSecondsPerPlank,
                    RepairScore = view.RepairScore,
                    InteractionRadius = view.InteractionRadius,
                    LinkedDoor = linkedDoor,
                    ExitWorldCell = exitWorld,
                    Outward = outward,
                    SpawnPosition = spawnPosition,
                    TearPosition = tearPosition
                };
                hatchRecords.Add(record);
                hatchesById[id] = record;
                hatchViews.Add(view);
            }

            GameLog.Info(
                GameLog.Session,
                "map objects discovered: doors=" + doorRecords.Count + " hatches=" + hatchRecords.Count);
            return true;
        }

        private static Vector2Int FallbackOutward(Vector2Int exitWorldCell)
        {
            Vector2Int outward;
            if (MapLayout.TryGetHatchOutward(exitWorldCell, out outward))
            {
                return outward;
            }

            return Vector2Int.left;
        }


        // ---------------------------------------------------------------- session lifecycle

        /// <summary>World cells blocked by closed doors and boarded hatches (fed into the nav grid).</summary>
        public Vector2Int[] CollectBlockedWorldCells()
        {
            var cells = new List<Vector2Int>();
            for (int i = 0; i < doorRecords.Count; i++)
            {
                Vector2Int[] doorCells = doorRecords[i].WorldCells;
                if (doorCells != null)
                {
                    cells.AddRange(doorCells);
                }
            }

            for (int i = 0; i < hatchRecords.Count; i++)
            {
                cells.Add(hatchRecords[i].ExitWorldCell);
            }

            return cells.ToArray();
        }

        /// <summary>World cells where the discovered spawn hatches open onto the map (player air-wall positions).</summary>
        public Vector2Int[] CollectHatchExitWorldCells()
        {
            var cells = new Vector2Int[hatchRecords.Count];
            for (int i = 0; i < hatchRecords.Count; i++)
            {
                cells[i] = hatchRecords[i].ExitWorldCell;
            }

            return cells;
        }

        /// <summary>
        /// Starts a session: converts object geometry to grid cells using the navigation
        /// origin, builds DoorLogic / HatchBoardRuntime per object, binds the views and marks
        /// unlinked (or linked-to-nothing) hatches as initially unlocked.
        /// </summary>
        public void BeginSession(
            NavigationGrid nav,
            TransactionService transactions,
            EconomyWallet wallet,
            RewardService rewards,
            IEventBus eventBus)
        {
            if (nav == null)
            {
                GameLog.Error(GameLog.Config, "map object session requires a navigation grid");
                return;
            }

            navigation = nav;
            bus = eventBus;
            unlockedHatchIds.Clear();

            for (int i = 0; i < doorRecords.Count; i++)
            {
                DoorRecord record = doorRecords[i];
                var gridCells = new Vector2Int[record.WorldCells.Length];
                for (int c = 0; c < record.WorldCells.Length; c++)
                {
                    gridCells[c] = ToGridCell(nav, record.WorldCells[c]);
                }

                record.GridCells = gridCells;
                var definition = new DoorDefinition(
                    record.Id,
                    record.View.Label,
                    record.View.Price,
                    gridCells,
                    record.View.OpeningMode,
                    record.View.OpenRound);
                DoorRecord capturedDoor = record;
                record.Logic = new DoorLogic(definition, transactions, wallet, () => OnDoorOpened(capturedDoor));
                record.View.Bind(record.Logic);
            }

            hatchDefinitions = new HatchDefinition[hatchRecords.Count];
            for (int i = 0; i < hatchRecords.Count; i++)
            {
                HatchRecord record = hatchRecords[i];
                record.ExitGridCell = ToGridCell(nav, record.ExitWorldCell);
                record.Valid = nav.InBounds(record.ExitGridCell.x, record.ExitGridCell.y);
                if (!record.Valid)
                {
                    GameLog.Warning(
                        GameLog.Config,
                        "hatch '" + record.Id + "' exit cell (" + record.ExitWorldCell.x + "," + record.ExitWorldCell.y + ") is outside the navigation grid; it stays locked and never spawns");
                }

                string linkedDoorId = record.LinkedDoor != null ? record.LinkedDoor.Id : string.Empty;
                record.Definition = new HatchDefinition(
                    record.Id,
                    linkedDoorId,
                    record.ExitGridCell,
                    record.SpawnPosition,
                    record.TearPosition,
                    record.MaxBoards,
                    record.TearSecondsPerPlank,
                    record.RepairSecondsPerPlank,
                    record.RepairScore,
                    record.InteractionRadius);
                hatchDefinitions[i] = record.Definition;

                HatchRecord capturedHatch = record;
                record.Runtime = new HatchBoardRuntime(record.Definition, rewards, (boards, max) => OnHatchBoardsChanged(capturedHatch, boards, max));

                bool initiallyUnlocked = record.Valid && record.LinkedDoor == null;
                record.Unlocked = initiallyUnlocked;
                if (initiallyUnlocked)
                {
                    unlockedHatchIds.Add(record.Id);
                }

                record.View.Bind(record.Runtime, initiallyUnlocked);
            }
        }

        /// <summary>Ends the session: unbinds every view (door colliders / hatch blockers restored) and clears runtime state.</summary>
        public void EndSession()
        {
            for (int i = 0; i < doorRecords.Count; i++)
            {
                DoorRecord record = doorRecords[i];
                if (record.View != null)
                {
                    record.View.Bind(null);
                }

                record.Logic = null;
                record.GridCells = null;
            }

            for (int i = 0; i < hatchRecords.Count; i++)
            {
                HatchRecord record = hatchRecords[i];
                if (record.View != null)
                {
                    record.View.Bind(null, false);
                }

                record.Runtime = null;
                record.Unlocked = false;
            }

            unlockedHatchIds.Clear();
            hatchDefinitions = new HatchDefinition[0];
            navigation = null;
            bus = null;
        }

        // ---------------------------------------------------------------- callbacks

        /// <summary>
        /// Round transition hook: FixedRound (special) doors whose configured Open Round has
        /// been reached open automatically - no gold is charged and there is no interaction.
        /// Each opened door goes through the same <see cref="OnDoorOpened"/> path as a paid
        /// opening (navigation cells open, linked hatches unlock, DoorOpened is published).
        /// Returns how many doors opened on this call.
        /// </summary>
        public int NotifyRoundStarted(int roundNumber)
        {
            int opened = 0;
            for (int i = 0; i < doorRecords.Count; i++)
            {
                DoorRecord record = doorRecords[i];
                if (record.Logic == null || !record.Logic.OpenIfDue(roundNumber))
                {
                    continue;
                }

                opened++;
                if (record.View != null)
                {
                    record.View.RefreshOpenState();
                }
            }

            if (opened > 0)
            {
                GameLog.Info(GameLog.Session, "round " + roundNumber + " started: fixed-round doors opened=" + opened);
            }

            return opened;
        }

        private void OnDoorOpened(DoorRecord door)
        {
            if (navigation != null && door.GridCells != null)
            {
                for (int i = 0; i < door.GridCells.Length; i++)
                {
                    navigation.SetWalkable(door.GridCells[i].x, door.GridCells[i].y, true);
                }
            }

            List<string> newlyUnlocked = null;
            for (int i = 0; i < hatchRecords.Count; i++)
            {
                HatchRecord hatch = hatchRecords[i];
                if (hatch.LinkedDoor != door || hatch.Unlocked || !hatch.Valid)
                {
                    continue;
                }

                hatch.Unlocked = true;
                unlockedHatchIds.Add(hatch.Id);
                hatch.View.SetUnlocked(true);
                if (newlyUnlocked == null)
                {
                    newlyUnlocked = new List<string>();
                }

                newlyUnlocked.Add(hatch.Id);
            }

            if (bus != null)
            {
                bus.Publish(new DoorOpened(door.Id));
                if (newlyUnlocked != null)
                {
                    for (int i = 0; i < newlyUnlocked.Count; i++)
                    {
                        bus.Publish(new HatchUnlocked(newlyUnlocked[i]));
                    }
                }
            }

            if (newlyUnlocked != null)
            {
                GameLog.Info(GameLog.Session, "door opened: " + door.Id + " -> unlocked hatches: " + newlyUnlocked.Count);
            }
            else
            {
                GameLog.Info(GameLog.Session, "door opened: " + door.Id);
            }
        }

        private void OnHatchBoardsChanged(HatchRecord hatch, int boards, int maxBoards)
        {
            if (navigation != null && hatch.Valid)
            {
                navigation.SetWalkable(hatch.ExitGridCell.x, hatch.ExitGridCell.y, boards <= 0);
            }

            if (hatch.View != null)
            {
                hatch.View.RefreshVisuals();
            }

            if (bus != null)
            {
                bus.Publish(new HatchBoardsChanged(hatch.Id, boards, maxBoards));
            }
        }

        // ---------------------------------------------------------------- queries

        public bool IsDoorOpen(string doorId)
        {
            DoorRecord record;
            return !string.IsNullOrEmpty(doorId) && doorsById.TryGetValue(doorId, out record)
                && record.Logic != null && record.Logic.IsOpen;
        }

        public bool IsHatchUnlocked(string hatchId)
        {
            return !string.IsNullOrEmpty(hatchId) && unlockedHatchIds.Contains(hatchId);
        }

        public int GetHatchBoards(string hatchId)
        {
            HatchRecord record;
            return !string.IsNullOrEmpty(hatchId) && hatchesById.TryGetValue(hatchId, out record) && record.Runtime != null
                ? record.Runtime.Boards
                : -1;
        }

        public bool TryGetHatchRuntime(string hatchId, out HatchBoardRuntime runtime)
        {
            runtime = null;
            HatchRecord record;
            if (string.IsNullOrEmpty(hatchId) || !hatchesById.TryGetValue(hatchId, out record))
            {
                return false;
            }

            runtime = record.Runtime;
            return runtime != null;
        }

        private static Vector2Int ToGridCell(NavigationGrid nav, Vector2Int worldCell)
        {
            return new Vector2Int(worldCell.x - nav.OriginX, worldCell.y - nav.OriginY);
        }

        private void ClearRecords()
        {
            doorRecords.Clear();
            hatchRecords.Clear();
            doorsById.Clear();
            hatchesById.Clear();
            doorViews.Clear();
            hatchViews.Clear();
            unlockedHatchIds.Clear();
            hatchDefinitions = new HatchDefinition[0];
            navigation = null;
            bus = null;
        }
    }
}
