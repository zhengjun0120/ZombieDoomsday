// @trace DR-34..DR-130 SYS-01 SYS-02 SYS-03 SYS-04 SYS-05 SYS-06 SYS-07 SYS-08 SYS-13
namespace ZombieDoomsday.Gameplay.Combat
{
    using System.Collections.Generic;
    using UnityEngine;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Config;
    using ZombieDoomsday.Core.Diagnostics;
    using ZombieDoomsday.Core.Events;
    using ZombieDoomsday.Core.Pooling;
    using ZombieDoomsday.Gameplay.Boards;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Map;
    using ZombieDoomsday.Gameplay.Navigation;
    using ZombieDoomsday.Gameplay.Player;
    using ZombieDoomsday.Gameplay.Rounds;
    using ZombieDoomsday.Gameplay.Stats;
    using ZombieDoomsday.Gameplay.Weapons;
    using ZombieDoomsday.Gameplay.Zombies;
    using ZombieDoomsday.Input;
    using ZombieDoomsday.Session;

    /// <summary>
    /// Combat orchestrator (MonoBehaviour, runs after CompositionRoot). Owns pure rule
    /// objects (PlayerSurvival, WeaponInventory, RoundFlow, EconomyWallet, RewardService,
    /// TransactionService, WeaponPurchasePointLogic, DoorLogic, HatchBoardRuntime,
    /// NavigationGrid, MapSpawnSelector), spawns pooled zombies and bullets, wires session
    /// lifecycle to combat/map reset and teardown, rewards and publishes events.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(0)]
    public sealed class CombatDirector : MonoBehaviour
    {
        public static CombatDirector Instance { get; private set; }

        [Header("Configs")]
        [SerializeField] private PlayerConfigAsset playerConfig;
        [SerializeField] private WeaponConfigAsset[] initialWeapons;
        [SerializeField] private ZombieConfigAsset zombieConfig;
        [SerializeField] private RoundConfigAsset roundConfig;
        [SerializeField] private WeaponConfigAsset buyPointWeaponConfig;
        [SerializeField] private MapConfigAsset mapConfig;

        [Header("Scene wiring")]
        [SerializeField] private PlayerView playerView;
        [SerializeField] private ZombieView zombiePrefab;
        [SerializeField] private BulletView bulletPrefab;
        [SerializeField] private CombatHudView hud;
        [SerializeField] private WeaponPurchasePointView purchasePointView;
        [SerializeField] private InteractionController interactionController;
        [SerializeField] private DoorView[] doorViews;
        [SerializeField] private SpawnHatchView[] hatchViews;

        private readonly List<ZombieView> activeZombies = new List<ZombieView>();
        private readonly List<BulletView> activeBullets = new List<BulletView>();
        private readonly List<EventSubscription> subscriptions = new List<EventSubscription>();

        private readonly Dictionary<string, DoorLogic> doorLogics = new Dictionary<string, DoorLogic>();
        private readonly Dictionary<string, DoorView> doorViewsById = new Dictionary<string, DoorView>();
        private readonly Dictionary<string, HatchBoardRuntime> hatchRuntimes = new Dictionary<string, HatchBoardRuntime>();
        private readonly Dictionary<string, SpawnHatchView> hatchViewsById = new Dictionary<string, SpawnHatchView>();
        private readonly HashSet<string> unlockedAreas = new HashSet<string>();
        private readonly MapSpawnSelector spawnSelector = new MapSpawnSelector();
        private readonly Dictionary<string, int> hatchTearCursors = new Dictionary<string, int>();

        private CompositionRoot root;
        private IEventBus bus;
        private ObjectPool<ZombieView> zombiePool;
        private ObjectPool<BulletView> bulletPool;
        private Transform runtimeRoot;

        private PlayerDefinition playerDef;
        private ZombieDefinition zombieDef;
        private MapDefinition mapDef;
        private StatBlock playerStats;
        private PlayerSurvival player;
        private WeaponInventory inventory;
        private RoundFlow roundFlow;

        private EconomyWallet wallet;
        private RewardService rewards;
        private TransactionService transactions;
        private WeaponPurchasePointLogic purchaseLogic;
        private NavigationGrid navigation;

        private Vector2 playerSpawnPosition;
        private long nextZombieUid;
        private long nextBulletUid;
        private bool runActive;

        public bool IsRunActive => runActive;
        public IReadOnlyList<ZombieView> ActiveZombies => activeZombies;
        public int ActiveZombieCount => activeZombies.Count;
        public int ActiveBulletCount => activeBullets.Count;
        public Vector2 PlayerPosition => playerView != null ? playerView.Position : Vector2.zero;

        public int RoundNumber => roundFlow != null ? roundFlow.RoundNumber : 1;
        public RoundPhase RoundPhaseState => roundFlow != null ? roundFlow.Phase : RoundPhase.Intermission;
        public float IntermissionRemaining => roundFlow != null ? roundFlow.IntermissionRemaining : 0f;
        public float PlayerHealth => player != null ? player.Health : 0f;
        public float PlayerMaxHealth => player != null ? player.MaxHealth : 0f;
        public bool IsPlayerDead => player == null || player.IsDead;
        public string WeaponName => inventory != null && inventory.Current != null ? inventory.Current.Definition.DisplayName : "";
        public int AmmoInMagazine => inventory != null && inventory.Current != null ? inventory.Current.AmmoInMagazine : 0;
        public int ReserveAmmo => inventory != null && inventory.Current != null ? inventory.Current.ReserveAmmo : 0;
        public bool IsReloading => inventory != null && inventory.Current != null && inventory.Current.IsReloading;

        public int Score => wallet != null ? wallet.Score : 0;
        public int Gold => wallet != null ? wallet.Gold : 0;
        public InteractionPrompt CurrentPrompt => interactionController != null ? interactionController.CurrentPrompt : default;

        public NavigationGrid Navigation => navigation;
        public IReadOnlyList<HatchDefinition> EligibleHatches => spawnSelector.Slots;

        public bool IsAreaUnlocked(string areaId)
        {
            return !string.IsNullOrEmpty(areaId) && unlockedAreas.Contains(areaId);
        }

        public bool IsDoorOpen(string doorId)
        {
            return !string.IsNullOrEmpty(doorId) && doorLogics.TryGetValue(doorId, out var logic) && logic.IsOpen;
        }

        public int GetHatchBoards(string hatchId)
        {
            return !string.IsNullOrEmpty(hatchId) && hatchRuntimes.TryGetValue(hatchId, out var runtime) ? runtime.Boards : -1;
        }

        private void Awake()
        {
            Instance = this;
            if (playerView != null)
            {
                playerSpawnPosition = playerView.transform.position;
            }
        }

        private void Start()
        {
            root = CompositionRoot.Instance;
            if (root == null)
            {
                GameLog.Error(GameLog.Session, "CombatDirector requires CompositionRoot in the scene; disabled");
                enabled = false;
                return;
            }

            if (!ValidateAndLoadConfigs())
            {
                enabled = false;
                return;
            }

            bus = root.Bus;
            runtimeRoot = new GameObject("CombatRuntime").transform;
            zombiePool = new ObjectPool<ZombieView>(CreateZombie, OnZombieGet, OnZombieRelease, 8);
            bulletPool = new ObjectPool<BulletView>(CreateBullet, OnBulletGet, OnBulletRelease, 16);

            subscriptions.Add(bus.Subscribe<SessionCleanedUp>(_ => Teardown()));
            subscriptions.Add(bus.Subscribe<SessionStarted>(_ => BeginRun()));

            if (root.Session.CurrentPhase == SessionPhase.Running)
            {
                BeginRun();
            }
        }

        private void Update()
        {
            if (!runActive || root == null || player == null || inventory == null || roundFlow == null)
            {
                return;
            }

            if (root.Session.CurrentPhase != SessionPhase.Running)
            {
                if (playerView != null)
                {
                    playerView.StopMotion();
                }

                if (interactionController != null)
                {
                    interactionController.CancelHold();
                }

                return;
            }

            float dt = root.Clock.DeltaTime;
            InputSnapshot input = root.CurrentInput;

            player.Tick(dt);

            WeaponRuntime weapon = inventory.Current;
            if (weapon != null)
            {
                weapon.Tick(dt);

                if (input.SwapPressed)
                {
                    inventory.TrySwap();
                    weapon = inventory.Current;
                }

                if (input.ReloadPressed)
                {
                    weapon.TryReload();
                }

                if (input.FireHeld)
                {
                    FireOutcome outcome = weapon.TryFire();
                    if (outcome == FireOutcome.Fired)
                    {
                        FireWeapon(weapon, input.AimWorld);
                    }
                }
            }

            if (playerView != null)
            {
                float moveSpeed = playerStats.Evaluate(StatId.PlayerMoveSpeed, playerDef.MoveSpeed);
                playerView.Tick(dt, input, input.AimWorld, moveSpeed, !player.IsDead);
            }

            if (interactionController != null && playerView != null)
            {
                bool playerMoved = input.Move.sqrMagnitude > 0.0001f;
                TransactionOutcome outcome = interactionController.Tick(
                    playerView.Position, input.InteractPressed, input.InteractHeld, dt, playerMoved);
                if (outcome.IsSuccess)
                {
                    PublishWallet();
                    bus.Publish(new PurchaseCompleted(purchaseLogic != null ? purchaseLogic.OfferLabel : string.Empty, outcome.Cost));
                }
            }

            roundFlow.Tick(dt);
            int spawnCount = roundFlow.RequestSpawns(dt);
            for (int i = 0; i < spawnCount; i++)
            {
                SpawnZombie(roundFlow.CurrentDefinition);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            for (int i = 0; i < subscriptions.Count; i++)
            {
                subscriptions[i].Dispose();
            }

            subscriptions.Clear();

            if (runActive)
            {
                Teardown();
            }
        }

        private bool ValidateAndLoadConfigs()
        {
            if (playerConfig == null || zombieConfig == null || roundConfig == null || buyPointWeaponConfig == null
                || mapConfig == null || initialWeapons == null || initialWeapons.Length == 0)
            {
                GameLog.Error(GameLog.Config, "CombatDirector configs missing; run menu ZombieDoomsday/Combat/Generate Combat Scene And Configs");
                return false;
            }

            var assets = new List<RuntimeConfigAsset> { playerConfig, zombieConfig, roundConfig, buyPointWeaponConfig, mapConfig };
            for (int i = 0; i < initialWeapons.Length; i++)
            {
                if (initialWeapons[i] == null)
                {
                    GameLog.Error(GameLog.Config, "CombatDirector initialWeapons contains null at index " + i);
                    return false;
                }

                assets.Add(initialWeapons[i]);
            }

            try
            {
                ConfigCatalog.Load(assets);
            }
            catch (ConfigValidationException ex)
            {
                GameLog.Error(GameLog.Config, "combat config validation failed: " + ex.Message);
                return false;
            }

            playerDef = playerConfig.ToDefinition();
            zombieDef = zombieConfig.ToDefinition();
            mapDef = mapConfig.ToDefinition();
            return true;
        }

        private void BeginRun()
        {
            if (runActive)
            {
                return;
            }

            playerStats = new StatBlock();
            player = new PlayerSurvival(playerDef, playerStats, null);
            player.Reset();

            wallet = new EconomyWallet();
            rewards = new RewardService(wallet);
            transactions = new TransactionService(wallet);

            inventory = new WeaponInventory(2);
            for (int i = 0; i < initialWeapons.Length && i < 2; i++)
            {
                inventory.Add(new WeaponRuntime(initialWeapons[i].ToDefinition()));
            }

            purchaseLogic = new WeaponPurchasePointLogic(
                buyPointWeaponConfig.ToDefinition(),
                buyPointWeaponConfig.PurchasePrice,
                buyPointWeaponConfig.RefillPrice,
                inventory,
                transactions,
                wallet);
            if (purchasePointView != null)
            {
                purchasePointView.BindLogic(purchaseLogic);
            }

            BuildMapRuntime();

            if (interactionController != null)
            {
                interactionController.BindForSession();
            }

            roundFlow = new RoundFlow(roundConfig.IntermissionSeconds, roundConfig.ToDefinitions());
            roundFlow.RoundStarted += OnRoundStarted;
            roundFlow.RoundCleared += OnRoundCleared;
            roundFlow.IntermissionStarted += OnIntermissionStarted;

            nextZombieUid = 0;
            nextBulletUid = 0;
            if (playerView != null)
            {
                playerView.ResetAt(playerSpawnPosition);
            }

            runActive = true;
            roundFlow.StartNewSession();
        }

        private void BuildMapRuntime()
        {
            navigation = mapDef.CreateNavigationGrid();

            unlockedAreas.Clear();
            for (int i = 0; i < mapDef.Areas.Length; i++)
            {
                if (mapDef.Areas[i].InitiallyUnlocked)
                {
                    unlockedAreas.Add(mapDef.Areas[i].Id);
                }
            }

            doorLogics.Clear();
            doorViewsById.Clear();
            if (doorViews != null)
            {
                for (int i = 0; i < doorViews.Length; i++)
                {
                    if (doorViews[i] != null && !string.IsNullOrEmpty(doorViews[i].DoorId))
                    {
                        doorViewsById[doorViews[i].DoorId] = doorViews[i];
                    }
                }
            }

            for (int i = 0; i < mapDef.Doors.Length; i++)
            {
                DoorDefinition doorDef = mapDef.Doors[i];
                string doorId = doorDef.Id;
                var logic = new DoorLogic(doorDef, transactions, wallet, () => OnDoorOpened(doorId));
                doorLogics[doorId] = logic;
                if (doorViewsById.TryGetValue(doorId, out var view))
                {
                    view.Bind(logic);
                }
            }

            hatchRuntimes.Clear();
            hatchViewsById.Clear();
            if (hatchViews != null)
            {
                for (int i = 0; i < hatchViews.Length; i++)
                {
                    if (hatchViews[i] != null && !string.IsNullOrEmpty(hatchViews[i].HatchId))
                    {
                        hatchViewsById[hatchViews[i].HatchId] = hatchViews[i];
                    }
                }
            }

            for (int i = 0; i < mapDef.Hatches.Length; i++)
            {
                HatchDefinition hatchDef = mapDef.Hatches[i];
                string hatchId = hatchDef.Id;
                var runtime = new HatchBoardRuntime(hatchDef, rewards, (boards, max) => OnHatchBoardsChanged(hatchId, boards, max));
                hatchRuntimes[hatchId] = runtime;
                if (hatchViewsById.TryGetValue(hatchId, out var view))
                {
                    view.Bind(runtime, unlockedAreas.Contains(hatchDef.AreaId));
                }
            }

            spawnSelector.Clear();
            hatchTearCursors.Clear();
        }

        private void Teardown()
        {
            if (!runActive)
            {
                return;
            }

            runActive = false;

            if (roundFlow != null)
            {
                roundFlow.RoundStarted -= OnRoundStarted;
                roundFlow.RoundCleared -= OnRoundCleared;
                roundFlow.IntermissionStarted -= OnIntermissionStarted;
                roundFlow = null;
            }

            for (int i = activeZombies.Count - 1; i >= 0; i--)
            {
                var zombie = activeZombies[i];
                if (zombie != null)
                {
                    zombiePool.Release(zombie);
                }
            }

            activeZombies.Clear();

            for (int i = activeBullets.Count - 1; i >= 0; i--)
            {
                var bullet = activeBullets[i];
                if (bullet != null)
                {
                    bulletPool.Release(bullet);
                }
            }

            activeBullets.Clear();

            if (interactionController != null)
            {
                interactionController.Clear();
            }

            if (purchasePointView != null)
            {
                purchasePointView.BindLogic(null);
            }

            foreach (var view in doorViewsById.Values)
            {
                if (view != null)
                {
                    view.Bind(null);
                }
            }

            foreach (var view in hatchViewsById.Values)
            {
                if (view != null)
                {
                    view.Bind(null, false);
                }
            }

            doorLogics.Clear();
            hatchRuntimes.Clear();
            unlockedAreas.Clear();
            spawnSelector.Clear();
            hatchTearCursors.Clear();
            navigation = null;

            if (playerView != null)
            {
                playerView.SetVisible(false);
            }

            player = null;
            inventory = null;
            playerStats = null;
            wallet = null;
            rewards = null;
            transactions = null;
            purchaseLogic = null;
            GameLog.Info(GameLog.Cleanup, "combat world torn down, active zombies=0 active bullets=0");
        }

        private void OnRoundStarted(int round)
        {
            spawnSelector.BeginRound(mapDef.Hatches, unlockedAreas);
            bus.Publish(new RoundStarted(round));
        }

        private void OnRoundCleared(int round)
        {
            bus.Publish(new RoundCleared(round));
        }

        private void OnIntermissionStarted(int nextRound, float seconds)
        {
            bus.Publish(new IntermissionStarted(nextRound, seconds));
        }

        private void OnDoorOpened(string doorId)
        {
            if (!doorLogics.TryGetValue(doorId, out var logic))
            {
                return;
            }

            DoorDefinition doorDef = logic.Definition;
            if (navigation != null)
            {
                for (int i = 0; i < doorDef.GridCells.Length; i++)
                {
                    Vector2Int cell = doorDef.GridCells[i];
                    navigation.SetWalkable(cell.x, cell.y, true);
                }
            }

            bool newlyUnlocked = !string.IsNullOrEmpty(doorDef.UnlocksAreaId) && unlockedAreas.Add(doorDef.UnlocksAreaId);
            if (newlyUnlocked)
            {
                for (int i = 0; i < mapDef.Hatches.Length; i++)
                {
                    if (mapDef.Hatches[i].AreaId == doorDef.UnlocksAreaId
                        && hatchViewsById.TryGetValue(mapDef.Hatches[i].Id, out var hatchView))
                    {
                        hatchView.SetAreaUnlocked(true);
                    }
                }
            }

            bus.Publish(new DoorOpened(doorId));
            if (newlyUnlocked)
            {
                bus.Publish(new AreaUnlocked(doorDef.UnlocksAreaId));
            }

            GameLog.Info(GameLog.Session, "door opened: " + doorId + " -> area unlocked: " + doorDef.UnlocksAreaId);
        }

        private void OnHatchBoardsChanged(string hatchId, int boards, int maxBoards)
        {
            if (navigation != null && mapDef != null)
            {
                for (int i = 0; i < mapDef.Hatches.Length; i++)
                {
                    if (mapDef.Hatches[i].Id == hatchId)
                    {
                        Vector2Int cell = mapDef.Hatches[i].ExitCell;
                        navigation.SetWalkable(cell.x, cell.y, boards <= 0);
                        break;
                    }
                }
            }

            if (hatchViewsById.TryGetValue(hatchId, out var view))
            {
                view.RefreshVisuals();
            }

            if (bus != null)
            {
                bus.Publish(new HatchBoardsChanged(hatchId, boards, maxBoards));
            }
        }

        private void PublishWallet()
        {
            if (wallet != null)
            {
                bus.Publish(new WalletChanged(wallet.Score, wallet.Gold));
            }
        }

        private void FireWeapon(WeaponRuntime weapon, Vector3 aimWorld)
        {
            if (playerView == null)
            {
                return;
            }

            Vector2 origin = playerView.Position;
            Vector2 aimDir = (Vector2)aimWorld - origin;
            if (aimDir.sqrMagnitude > 0.0001f)
            {
                aimDir.Normalize();
            }
            else
            {
                aimDir = playerView.AimDirection;
            }

            SpawnBullet(origin + aimDir * weapon.Definition.MuzzleOffset, aimDir, weapon);
        }

        private void SpawnZombie(RoundDefinition definition)
        {
            if (zombiePool == null || zombiePrefab == null || playerView == null || navigation == null)
            {
                return;
            }

            if (!spawnSelector.TryGetNext(out HatchDefinition hatchDef))
            {
                return;
            }

            hatchRuntimes.TryGetValue(hatchDef.Id, out HatchBoardRuntime hatchRuntime);
            long spawnUid = ++nextZombieUid;
            int tearSlot = PickTearSlot(hatchDef.Id);
            Vector2 exitCenter = navigation.CellCenter(hatchDef.ExitCell.x, hatchDef.ExitCell.y);
            Vector2 tearSpot = HatchTearSlots.PositionFor(hatchDef.TearPosition, exitCenter, hatchDef.SpawnPosition, tearSlot);
            var jitter = new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(-0.15f, 0.15f));
            ZombieView view = zombiePool.Get();
            view.Activate(
                zombieDef,
                definition.HealthMultiplier,
                definition.SpeedMultiplier,
                hatchDef.SpawnPosition + jitter,
                tearSpot,
                hatchRuntime,
                navigation,
                spawnUid,
                hatchDef.Id,
                tearSlot,
                playerView,
                root.Clock,
                HandleZombieDied,
                HandleZombieHit,
                HandleZombieAttack);
            activeZombies.Add(view);
        }

        /// <summary>
        /// Picks the first tear slot at this hatch that no currently tearing zombie occupies
        /// (ring cursor when all slots are busy), so several zombies tear side by side
        /// instead of colliding over one point and blocking each other.
        /// </summary>
        private int PickTearSlot(string hatchId)
        {
            int usedMask = 0;
            for (int i = 0; i < activeZombies.Count; i++)
            {
                ZombieView zombie = activeZombies[i];
                if (zombie != null && zombie.IsActive && zombie.IsTearing && zombie.HatchId == hatchId)
                {
                    int slot = ((zombie.TearSlot % HatchTearSlots.SlotCount) + HatchTearSlots.SlotCount) % HatchTearSlots.SlotCount;
                    usedMask |= 1 << slot;
                }
            }

            int cursor;
            if (!hatchTearCursors.TryGetValue(hatchId, out cursor))
            {
                cursor = 0;
            }

            for (int i = 0; i < HatchTearSlots.SlotCount; i++)
            {
                int slot = (cursor + i) % HatchTearSlots.SlotCount;
                if ((usedMask & (1 << slot)) == 0)
                {
                    hatchTearCursors[hatchId] = slot + 1;
                    return slot;
                }
            }

            hatchTearCursors[hatchId] = cursor + 1;
            return cursor % HatchTearSlots.SlotCount;
        }

        private void SpawnBullet(Vector2 origin, Vector2 direction, WeaponRuntime weapon)
        {
            if (bulletPool == null || bulletPrefab == null)
            {
                return;
            }

            long bulletUid = ++nextBulletUid;
            BulletView bullet = bulletPool.Get();
            bullet.Launch(
                origin,
                direction,
                weapon.Definition.BulletSpeed,
                weapon.Damage,
                weapon.Definition.BulletLifetimeSeconds,
                bulletUid,
                root.Clock,
                HandleBulletDespawn);
            activeBullets.Add(bullet);
        }

        private void HandleZombieHit(ZombieView view, long hitUid)
        {
            if (rewards == null)
            {
                return;
            }

            RewardOutcome outcome = rewards.TryGrant("hit:" + hitUid, zombieDef.HitScore);
            if (outcome.Granted)
            {
                PublishWallet();
            }
        }

        private void HandleZombieDied(ZombieView view)
        {
            if (view == null)
            {
                return;
            }

            Vector2 position = view.Position;
            long spawnUid = view.SpawnUid;
            if (activeZombies.Remove(view) && zombiePool != null)
            {
                zombiePool.Release(view);
            }

            int round = roundFlow != null ? roundFlow.RoundNumber : 1;
            bus.Publish(new ZombieKilled(position, round));

            if (rewards != null)
            {
                RewardOutcome outcome = rewards.TryGrant("kill:" + spawnUid, zombieDef.KillScore);
                if (outcome.Granted)
                {
                    PublishWallet();
                }
            }

            roundFlow?.NotifyZombieDied();
        }

        private void HandleZombieAttack(float damage)
        {
            if (player == null || !runActive)
            {
                return;
            }

            DamageOutcome outcome = player.TakeDamage(damage);
            if (outcome == DamageOutcome.Ignored)
            {
                return;
            }

            if (interactionController != null)
            {
                interactionController.CancelHold();
            }

            bus.Publish(new PlayerDamaged(player.Health, player.MaxHealth));
            if (outcome == DamageOutcome.Died)
            {
                int round = roundFlow != null ? roundFlow.RoundNumber : 1;
                bus.Publish(new PlayerDied(round));
                root.Session.EndSession("playerDeath");
                if (interactionController != null)
                {
                    interactionController.Clear();
                }
            }
        }

        private void HandleBulletDespawn(BulletView bullet)
        {
            if (bullet == null)
            {
                return;
            }

            if (activeBullets.Remove(bullet) && bulletPool != null)
            {
                bulletPool.Release(bullet);
            }
        }

        private ZombieView CreateZombie()
        {
            ZombieView view = Instantiate(zombiePrefab, runtimeRoot);
            view.gameObject.SetActive(false);
            return view;
        }

        private void OnZombieGet(ZombieView view)
        {
            view.gameObject.SetActive(true);
        }

        private void OnZombieRelease(ZombieView view)
        {
            view.Deactivate();
        }

        private BulletView CreateBullet()
        {
            BulletView view = Instantiate(bulletPrefab, runtimeRoot);
            view.gameObject.SetActive(false);
            return view;
        }

        private void OnBulletGet(BulletView view)
        {
            view.gameObject.SetActive(true);
        }

        private void OnBulletRelease(BulletView view)
        {
            view.Stop();
            view.gameObject.SetActive(false);
        }
    }
}
