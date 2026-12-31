// @trace DR-34..DR-185 SYS-01 SYS-02 SYS-03 SYS-04 SYS-05 SYS-06 SYS-07 SYS-08 SYS-09 SYS-10 SYS-11 SYS-12 SYS-13 SYS-14
namespace ZombieDoomsday.Gameplay.Combat
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using ZombieDoomsday.Audio;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Config;
    using ZombieDoomsday.Core.Diagnostics;
    using ZombieDoomsday.Core.Events;
    using ZombieDoomsday.Core.Pooling;
    using ZombieDoomsday.Gameplay.Boards;
    using ZombieDoomsday.Gameplay.Common;
    using ZombieDoomsday.Gameplay.Drinks;
    using ZombieDoomsday.Gameplay.Drops;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Map;
    using ZombieDoomsday.Gameplay.MysteryBox;
    using ZombieDoomsday.Gameplay.Navigation;
    using ZombieDoomsday.Gameplay.Player;
    using ZombieDoomsday.Gameplay.Rounds;
    using ZombieDoomsday.Gameplay.Stats;
    using ZombieDoomsday.Gameplay.Upgrades;
    using ZombieDoomsday.Gameplay.Weapons;
    using ZombieDoomsday.Gameplay.Zombies;
    using ZombieDoomsday.Input;
    using ZombieDoomsday.Session;

    /// <summary>
    /// Combat orchestrator (MonoBehaviour, runs after CompositionRoot). Owns pure rule
    /// objects (PlayerSurvival, WeaponInventory, WeaponStatService, WeaponUpgradeRegistry,
    /// DrinkLoadout, ReviveService, UpgradeStationLogic, MysteryBoxLogic, TimedBuffsRuntime,
    /// DropService, RoundFlow, EconomyWallet, RewardService, TransactionService,
    /// WeaponPurchasePointLogic, DoorLogic, HatchBoardRuntime, NavigationGrid,
    /// MapSpawnSelector), spawns pooled zombies, bullets and drops, wires session lifecycle
    /// to combat/map/growth reset and teardown, rewards and publishes events.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(0)]
    public sealed class CombatDirector : MonoBehaviour
    {
        private const string DoubleDamageSourceId = "drop:double_damage";
        private const float ToastSeconds = 2.5f;
        private const int DebugGoldMax = 9999999;
        // Start the reload-end cue a little before the reload completes so its transient lands on the finish moment.
        private const float ReloadEndLeadSeconds = 0.22f;

        public static CombatDirector Instance { get; private set; }

        [Header("Configs")]
        [SerializeField] private PlayerConfigAsset playerConfig;
        [SerializeField] private WeaponConfigAsset[] initialWeapons;
        [SerializeField] private ZombieConfigAsset[] zombieConfigs;
        [SerializeField] private RoundConfigAsset roundConfig;

        [Header("Growth configs")]
        [SerializeField] private DrinkConfigAsset[] drinkConfigs;
        [SerializeField] private UpgradeStationConfigAsset upgradeStationConfig;
        [SerializeField] private MysteryBoxConfigAsset mysteryBoxConfig;
        [SerializeField] private ReviveConfigAsset reviveConfig;
        [SerializeField] private DropConfigAsset dropConfig;

        [Header("Debug configs (optional)")]
        [Tooltip("Debug-only economy config: starting gold per run and live gold tweaks from its Inspector panel.")]
        [SerializeField] private DebugConfigAsset debugConfig;

        [Header("Scene wiring")]
        [SerializeField] private PlayerView playerView;
        [SerializeField] private ZombieView zombiePrefab;
        [SerializeField] private BulletView bulletPrefab;
        [SerializeField] private EnemyProjectileView enemyProjectilePrefab;
        [SerializeField] private CombatHudView hud;
        [SerializeField] private WeaponPurchasePointView[] purchasePointViews;
        [SerializeField] private InteractionController interactionController;

        [Header("Growth scene wiring")]
        [SerializeField] private DrinkMachineView[] drinkMachineViews;
        [SerializeField] private UpgradeStationView[] upgradeStationViews;
        [SerializeField] private MysteryBoxView[] mysteryBoxViews;
        [SerializeField] private DropView dropPrefab;

        [Header("HUD text (optional; built-in English defaults when empty)")]
        [SerializeField] private HudTextConfigAsset hudTextConfig;

        [Header("Camera (optional; created at runtime when empty)")]
        [SerializeField] private CameraFollow2D cameraFollow;

        private sealed class ActiveDrop
        {
            public DropView View;
            public DropKind Kind;
            public float Remaining;
        }

        private readonly List<ZombieView> activeZombies = new List<ZombieView>();
        private readonly List<BulletView> activeBullets = new List<BulletView>();
        private readonly List<EnemyProjectileView> activeEnemyProjectiles = new List<EnemyProjectileView>();
        private readonly List<ActiveDrop> activeDrops = new List<ActiveDrop>();
        private readonly List<SpawnRequest> spawnRequests = new List<SpawnRequest>();
        private readonly List<EventSubscription> subscriptions = new List<EventSubscription>();
        private readonly Dictionary<string, ZombieDefinition> zombieDefs = new Dictionary<string, ZombieDefinition>();

        private readonly Dictionary<string, DrinkMachineLogic> drinkLogics = new Dictionary<string, DrinkMachineLogic>();
        private readonly MapSpawnSelector spawnSelector = new MapSpawnSelector();
        private readonly Dictionary<string, int> hatchTearCursors = new Dictionary<string, int>();
        private readonly List<BossSpawnZoneView> bossSpawnZones = new List<BossSpawnZoneView>();
        private readonly List<BossSpawnZoneLogic> bossSpawnLogics = new List<BossSpawnZoneLogic>();
        private readonly Dictionary<long, GameObject> bossBarriers = new Dictionary<long, GameObject>();
        private CombatLightingRig lightingRig;

        private CompositionRoot root;
        private IEventBus bus;
        private ObjectPool<ZombieView> zombiePool;
        private ObjectPool<BulletView> bulletPool;
        private ObjectPool<EnemyProjectileView> enemyProjectilePool;
        private ObjectPool<DropView> dropPool;
        private Transform runtimeRoot;
        private CombatFeedback feedback;
        private CombatSounds sounds;
        private readonly Dictionary<string, int> boardCounts = new Dictionary<string, int>();
        private MapSceneTiles mapTiles;
        private MapObjectSystem mapObjects;

        private PlayerDefinition playerDef;
        private ZombieDefinition defaultZombieDef;
        private StatBlock playerStats;
        private PlayerSurvival player;
        private WeaponInventory inventory;
        private WeaponSpread spread;
        private RoundFlow roundFlow;

        private EconomyWallet wallet;
        private RewardService rewards;
        private TransactionService transactions;
        private NavigationGrid navigation;

        private WeaponStatService weaponStats;
        private WeaponUpgradeRegistry upgrades;
        private DrinkLoadout drinks;
        private ReviveService revives;
        private UpgradeStationLogic upgradeLogic;
        private MysteryBoxLogic[] mysteryLogics = new MysteryBoxLogic[0];
        private TimedBuffsRuntime buffs;
        private DropService drops;
        private DropDefinition dropDef;
        private IRandomSource random;
        private string toastText = string.Empty;
        private float toastRemaining;
        private bool reviveJustTriggered;
        private bool reloadActive;
        private bool reloadEndCuePublished;
        private string reloadWeaponId = string.Empty;
        private string reloadWeaponName = string.Empty;

        private Vector2 playerSpawnPosition;
        private long nextZombieUid;
        private bool runActive;

        public bool IsRunActive => runActive;
        public IReadOnlyList<ZombieView> ActiveZombies => activeZombies;
        public int ActiveZombieCount => activeZombies.Count;
        public int ActiveBulletCount => activeBullets.Count;
        public Vector2 PlayerPosition => playerView != null ? playerView.Position : Vector2.zero;

        public SessionPhase Phase => root != null && root.Session != null ? root.Session.CurrentPhase : SessionPhase.Ready;

        /// <summary>
        /// True only when the composition root is present WITH a live session. After a domain
        /// reload in the middle of Play mode (scripts recompiled while playing) the root object
        /// survives while its session is gone; treat that as "not running" instead of throwing.
        /// </summary>
        private bool IsSessionRunning =>
            root != null && root.Session != null && root.Session.CurrentPhase == SessionPhase.Running;
        public int RemainingEnemies => roundFlow?.RemainingEnemies ?? 0;
        public int MagazineSize => inventory?.Current?.MagazineSize ?? 0;
        public bool CanSwapWeapon => inventory != null && inventory.Count > 1;
        public float MovementSpread01 => spread?.Movement01 ?? 0f;
        public float ReloadProgress => inventory?.Current?.ReloadProgress01 ?? 0f;
        public float RepairProgress => interactionController != null && interactionController.CurrentTarget is SpawnHatchView hatch
            ? hatch.RepairProgress01 : 0f;

        public int RoundNumber => roundFlow != null ? roundFlow.RoundNumber : 1;
        public RoundPhase RoundPhaseState => roundFlow != null ? roundFlow.Phase : RoundPhase.Intermission;
        public bool CanStartNextRound => runActive && roundFlow != null && roundFlow.CanStartNextRound;

        /// <summary>
        /// True during the rest phase whose pending round is when a special (FixedRound) door
        /// opens automatically; the HUD top-centre prompt then shows the final-challenge text.
        /// </summary>
        public bool IsFinalChallengePending
        {
            get
            {
                if (!CanStartNextRound || mapObjects == null)
                {
                    return false;
                }

                int openRound = mapObjects.NextFixedDoorOpenRound;
                return openRound > 0 && roundFlow.RoundNumber >= openRound;
            }
        }
        public float PlayerHealth => player != null ? player.Health : 0f;
        public float PlayerMaxHealth => player != null ? player.MaxHealth : 0f;
        public bool IsPlayerDead => player == null || player.IsDead;
        public string WeaponName => inventory != null && inventory.Current != null ? inventory.Current.Definition.DisplayName : "";
        public string CurrentWeaponId => inventory != null && inventory.Current != null ? inventory.Current.Definition.WeaponId : string.Empty;
        public int AmmoInMagazine => inventory != null && inventory.Current != null ? inventory.Current.AmmoInMagazine : 0;
        public int ReserveAmmo => inventory != null && inventory.Current != null ? inventory.Current.ReserveAmmo : 0;
        public bool IsReloading => inventory != null && inventory.Current != null && inventory.Current.IsReloading;

        public int Kills { get; private set; }
        public int Score => wallet != null ? wallet.Score : 0;
        public int Gold => wallet != null ? wallet.Gold : 0;

        /// <summary>Debug gold granted to every fresh run (0 when no debug config is assigned).</summary>
        public int DebugStartingGold
        {
            get
            {
                if (debugConfig == null)
                {
                    return 0;
                }

                int value = debugConfig.StartingGold;
                return value > DebugGoldMax ? DebugGoldMax : value;
            }
        }

        public InteractionPrompt CurrentPrompt => interactionController != null ? interactionController.CurrentPrompt : default;

        public NavigationGrid Navigation => navigation;
        public IReadOnlyList<HatchDefinition> EligibleHatches => spawnSelector.Slots;

        public int RevivesAvailable => revives != null ? revives.Available : 0;
        public bool IsDoubleDamageActive => buffs != null && buffs.DoubleDamageActive;
        public float DoubleDamageRemaining => buffs != null ? buffs.DoubleDamageRemaining : 0f;
        public bool IsInfiniteAmmoActive => buffs != null && buffs.InfiniteAmmoActive;
        public float InfiniteAmmoRemaining => buffs != null ? buffs.InfiniteAmmoRemaining : 0f;
        public bool IsCurrentWeaponDeviceUpgraded => upgrades != null && inventory != null && inventory.Current != null && upgrades.HasDeviceUpgrade(inventory.Current);
        public int CurrentWeaponMysteryStacks => upgrades != null && inventory != null && inventory.Current != null ? upgrades.GetMysteryStacks(inventory.Current) : 0;
        public int OwnedDrinkCount => drinks != null ? drinks.Count : 0;
        public int ActiveDropCount => activeDrops.Count;
        public string ToastText => toastText ?? string.Empty;

        /// <summary>Active HUD text config (never null: falls back to the built-in defaults).</summary>
        public HudTextConfigAsset HudText => hudTextConfig != null ? hudTextConfig : HudTextConfigAsset.Default;

        /// <summary>Player base attributes currently in use (reloaded from PlayerConfig).</summary>
        public PlayerDefinition PlayerBaseDefinition => playerDef;
        public CameraFollow2D CameraFollow => cameraFollow;

        public bool IsHatchUnlocked(string hatchId)
        {
            return mapObjects != null && mapObjects.IsHatchUnlocked(hatchId);
        }

        public bool IsDoorOpen(string doorId)
        {
            return mapObjects != null && mapObjects.IsDoorOpen(doorId);
        }

        public int GetHatchBoards(string hatchId)
        {
            return mapObjects != null ? mapObjects.GetHatchBoards(hatchId) : -1;
        }

        /// <summary>
        /// Intermission prompt entry (Tab key / HUD "Press TAB to continue" text): leaves the
        /// intermission rest phase and begins the pending round. Refused while a round is
        /// running or the session is not Running.
        /// </summary>
        public bool RequestStartNextRound()
        {
            if (!runActive || roundFlow == null || !IsSessionRunning)
            {
                return false;
            }

            return roundFlow.StartNextRound();
        }

        public bool OwnsDrink(string drinkId)
        {
            return drinks != null && drinks.Owns(drinkId);
        }

        /// <summary>How many times the drink was bought this run (0..max purchases).</summary>
        public int DrinkPurchaseCount(string drinkId)
        {
            return drinks != null ? drinks.PurchaseCount(drinkId) : 0;
        }

        /// <summary>
        /// Editor Inspector entry (Drink panel): re-binds drink machine logics from the
        /// current config assets while playing (new prices, purchase limits and effects apply
        /// to purchases from now on; already bought purchases and their stacked sources stay).
        /// </summary>
        public void ReloadDrinkConfigs()
        {
            if (!runActive || transactions == null || wallet == null || drinks == null || weaponStats == null)
            {
                return;
            }

            BindDrinkMachines();
        }

        /// <summary>
        /// Editor Inspector entry (PlayerConfig panel): re-reads PlayerConfig and applies the
        /// new base attributes to the running player immediately (max health, move speed,
        /// regeneration), keeping the run state. Also picked up automatically at Ctrl+R.
        /// </summary>
        public void ReloadPlayerConfig()
        {
            if (playerConfig == null)
            {
                return;
            }

            playerDef = playerConfig.ToDefinition();
            if (player != null)
            {
                player.UpdateDefinition(playerDef);
            }
        }

        /// <summary>
        /// Debug entry (DebugConfig Inspector panel): overwrites current gold immediately
        /// (clamped to 0..DebugGoldMax) and publishes WalletChanged. Score is untouched.
        /// Returns false when no run is active.
        /// </summary>
        public bool DebugSetGold(int gold)
        {
            if (!runActive || wallet == null)
            {
                return false;
            }

            int before = wallet.Gold;
            wallet.SetGold(ClampDebugGold(gold));
            PublishWallet();
            GameLog.Info(GameLog.Session, "debug gold set: " + before + " -> " + wallet.Gold);
            return true;
        }

        /// <summary>
        /// Debug entry (DebugConfig Inspector panel): adds delta to current gold (result
        /// clamped to 0..DebugGoldMax) and publishes WalletChanged. Score is untouched.
        /// Returns false when no run is active.
        /// </summary>
        public bool DebugAddGold(int delta)
        {
            if (!runActive || wallet == null)
            {
                return false;
            }

            int before = wallet.Gold;
            long target = (long)before + delta;
            int clamped = target < 0L ? 0 : target > DebugGoldMax ? DebugGoldMax : (int)target;
            wallet.SetGold(clamped);
            PublishWallet();
            GameLog.Info(GameLog.Session, "debug gold add: " + before + " + " + delta + " -> " + wallet.Gold);
            return true;
        }

        private static int ClampDebugGold(int gold)
        {
            if (gold < 0)
            {
                return 0;
            }

            return gold > DebugGoldMax ? DebugGoldMax : gold;
        }

        private void EnsureCameraFollow()
        {
            if (cameraFollow == null)
            {
                Camera main = Camera.main;
                if (main != null)
                {
                    cameraFollow = main.GetComponent<CameraFollow2D>();
                    if (cameraFollow == null)
                    {
                        cameraFollow = main.gameObject.AddComponent<CameraFollow2D>();
                    }
                }
            }

            if (cameraFollow != null)
            {
                cameraFollow.FollowEnabled = true;
            }
        }

        private void Awake()
        {
            Instance = this;
            if (hud != null) hud.Bind(this);
            if (playerView != null)
            {
                playerSpawnPosition = playerView.transform.position;
            }
        }

        private void Start()
        {
            root = CompositionRoot.Instance;
            if (root == null || root.Session == null || root.Bus == null)
            {
                GameLog.Error(GameLog.Session, "CombatDirector requires an initialized CompositionRoot in the scene; disabled");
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
            feedback = new CombatFeedback(runtimeRoot, hud);
            sounds = new CombatSounds(runtimeRoot, bus, subscriptions);
            if (playerView != null) feedback.AddShadow(playerView.transform);
            zombiePool = new ObjectPool<ZombieView>(CreateZombie, OnZombieGet, OnZombieRelease, 8);
            bulletPool = new ObjectPool<BulletView>(CreateBullet, OnBulletGet, OnBulletRelease, 16);
            if (enemyProjectilePrefab == null)
            {
                enemyProjectilePrefab = CreateFallbackEnemyProjectile();
            }

            enemyProjectilePool = new ObjectPool<EnemyProjectileView>(CreateEnemyProjectile, OnEnemyProjectileGet, OnEnemyProjectileRelease, 8);
            dropPool = new ObjectPool<DropView>(CreateDrop, OnDropGet, OnDropRelease, 8);

            if (!BuildMapObjects())
            {
                enabled = false;
                return;
            }

            CollectBossSpawnZones();
            InstallLighting();
            FloorDetail.Draw(mapTiles, runtimeRoot);
            subscriptions.Add(bus.Subscribe<HatchBoardsChanged>(OnBoardsChanged));
            EnsureCameraFollow();

            subscriptions.Add(bus.Subscribe<SessionCleanedUp>(_ => Teardown()));
            subscriptions.Add(bus.Subscribe<SessionStarted>(_ => BeginRun()));

            if (root.Session != null && root.Session.CurrentPhase == SessionPhase.Running)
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

            if (!IsSessionRunning)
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
            feedback.Tick(dt);
            InputSnapshot input = root.CurrentInput;

            // 0. Intermission prompt: Tab starts the pending round (the HUD top prompt says
            //    "Press TAB to continue..." while roundFlow waits in intermission).
            if (input.NextRoundPressed)
            {
                RequestStartNextRound();
            }

            // 1. Player survival (invulnerability window / regen).
            player.Tick(dt);

            // 2. Timed drop buff expiry.
            if (buffs != null)
            {
                HandleBuffExpiry(buffs.Tick(dt));
            }

            // 3. World drops: lifetime and auto pickup.
            TickDrops(dt);

            // 4. Mystery box spin completion (fixed result applied here). Each box has its
            //    own state machine so two boxes can be opened independently.
            for (int i = 0; i < mysteryLogics.Length; i++)
            {
                MysteryBoxLogic logic = mysteryLogics[i];
                if (logic != null && logic.Tick(dt))
                {
                    MysteryBoxView view = mysteryBoxViews != null && i < mysteryBoxViews.Length ? mysteryBoxViews[i] : null;
                    HandleMysteryCompleted(logic, view);
                }
            }

            // 5. Toast timer.
            if (toastRemaining > 0f)
            {
                toastRemaining -= dt;
                if (toastRemaining <= 0f)
                {
                    toastRemaining = 0f;
                    toastText = string.Empty;
                }
            }

            // Sample movement before firing, including the first frame of a strafe.
            bool playerMoved = input.Move.sqrMagnitude > 0.0001f;
            spread.Tick(dt, playerMoved);

            // 6. Weapon: cooldown, swap, reload, fire (infinite ammo skips consumption).
            WeaponRuntime weapon = inventory.Current;
            if (weapon != null)
            {
                bool wasReloading = weapon.IsReloading;
                int shellsLoaded = weapon.Tick(dt);
                for (int i = 0; i < shellsLoaded; i++)
                {
                    bus.Publish(new WeaponShellLoaded(
                        weapon.Definition.WeaponId,
                        weapon.Definition.DisplayName,
                        weapon.AmmoInMagazine,
                        weapon.IsReloading,
                        ShellSeconds(weapon)));
                }

                if (wasReloading && !weapon.IsReloading && reloadActive)
                {
                    FinishReload(true);
                }
                else if (reloadActive && weapon.IsReloading && !reloadEndCuePublished
                    && weapon.ReloadRemaining <= ReloadEndLeadSeconds)
                {
                    reloadEndCuePublished = true;
                    bus.Publish(new WeaponReloadEnding(reloadWeaponId, reloadWeaponName, weapon.ReloadRemaining));
                }

                if (input.SwapPressed && inventory.TrySwap())
                {
                    weapon = inventory.Current;
                    if (weapon != null)
                    {
                        bus.Publish(new WeaponSwitched(weapon.Definition.WeaponId, weapon.Definition.DisplayName));
                    }
                }

                if (input.ReloadPressed)
                {
                    if (weapon.TryReload() == ReloadOutcome.Started)
                    {
                        BeginReload(weapon);
                    }
                }

                if (input.FireHeld)
                {
                    bool consumeAmmo = buffs == null || !buffs.InfiniteAmmoActive;
                    FireOutcome outcome = weapon.TryFire(consumeAmmo);
                    if (outcome == FireOutcome.Fired)
                    {
                        FireWeapon(weapon, input.AimWorld);
                        bus.Publish(new WeaponFired(weapon.Definition.WeaponId, weapon.Definition.DisplayName, weapon.FireInterval));
                    }
                }

                // Automatic reloads start inside TryFire (last round fired, or firing on an
                // empty magazine); open the reload lifecycle for every path so the end cue
                // and audio always line up.
                if (!reloadActive && weapon.IsReloading)
                {
                    BeginReload(weapon);
                }
            }

            // 7. Player view (movement/aim driven by stats).
            if (playerView != null)
            {
                float moveSpeed = playerStats.Evaluate(StatId.PlayerMoveSpeed, playerDef.MoveSpeed);
                playerView.SetWeaponVisual(CurrentWeaponId);
                playerView.Tick(dt, input, input.AimWorld, moveSpeed, !player.IsDead);
                if (!player.IsDead) sounds.Tick(dt, playerView.Position, playerMoved, activeZombies);
            }

            // 8. Interactions (purchases go through TransactionService; gold only).
            if (interactionController != null && playerView != null)
            {
                TransactionOutcome outcome = interactionController.Tick(
                    playerView.Position, input.InteractPressed, input.InteractHeld, dt, playerMoved);
                if (outcome.IsSuccess)
                {
                    InteractableBehaviour target = interactionController.CurrentTarget;
                    string label = target != null ? target.OfferLabel : string.Empty;
                    PublishWallet();
                    bus.Publish(new PurchaseCompleted(label, outcome.Cost));
                    if (target != null)
                        feedback.Reward(target.transform.position, false, target is MysteryBoxView);
                    HandlePurchaseFeedback(target, outcome.Cost);
                }
                else if (outcome.Result == TransactionResult.RefusedInsufficientGold)
                {
                    sounds.Play(Cue.Denied, 0.4f);
                }
            }

            // 9. Rounds and spawning (intermission waits for Tab / RequestStartNextRound);
            //    each request carries its zombie kind and optional fixed hatch.
            spawnRequests.Clear();
            int spawnCount = roundFlow.RequestSpawns(dt, spawnRequests);
            for (int i = 0; i < spawnCount && i < spawnRequests.Count; i++)
            {
                SpawnZombie(roundFlow.CurrentDefinition, spawnRequests[i]);
            }

            // 9b. Boss spawn zones: the first time the player walks into a zone its boss
            //     appears at the zone's Spawn Point (one trigger per run).
            if (bossSpawnLogics.Count > 0 && playerView != null && !player.IsDead)
            {
                Vector2 playerPos = playerView.Position;
                for (int i = 0; i < bossSpawnLogics.Count; i++)
                {
                    BossSpawnZoneLogic zoneLogic = bossSpawnLogics[i];
                    if (zoneLogic == null || !zoneLogic.TryTrigger(playerPos))
                    {
                        continue;
                    }

                    SpawnBoss(bossSpawnZones[i], zoneLogic);
                }
            }

            // 10. Reload lifecycle: catch every cancellation path (weapon swap, weapon
            //     replacement, ammo refill, pickup) and publish the end fact exactly once.
            WeaponRuntime currentWeapon = inventory != null ? inventory.Current : null;
            bool reloadStillRunning = currentWeapon != null
                && currentWeapon.IsReloading
                && currentWeapon.Definition.WeaponId == reloadWeaponId;
            if (reloadActive && !reloadStillRunning)
            {
                FinishReload(false);
            }
        }

        private void BeginReload(WeaponRuntime weapon)
        {
            if (reloadActive)
            {
                FinishReload(false);
            }

            reloadActive = true;
            reloadEndCuePublished = false;
            reloadWeaponId = weapon.Definition.WeaponId;
            reloadWeaponName = weapon.Definition.DisplayName;
            bus.Publish(new WeaponReloadStarted(reloadWeaponId, reloadWeaponName, ShellSeconds(weapon)));
        }

        /// <summary>Per-shell reload time after reload-speed modifiers; 0 for magazine reloads.</summary>
        private static float ShellSeconds(WeaponRuntime weapon)
        {
            if (weapon == null || !weapon.Definition.ShellByShellReload)
            {
                return 0f;
            }

            int magazine = weapon.Definition.MagazineSize;
            return magazine > 0 ? weapon.ReloadSeconds / magazine : 0f;
        }

        private void FinishReload(bool completed)
        {
            if (!reloadActive)
            {
                return;
            }

            reloadActive = false;
            string weaponId = reloadWeaponId;
            string weaponName = reloadWeaponName;
            reloadWeaponId = string.Empty;
            reloadWeaponName = string.Empty;
            if (completed && !reloadEndCuePublished)
            {
                bus.Publish(new WeaponReloadEnding(weaponId, weaponName, 0f));
            }

            reloadEndCuePublished = false;
            bus.Publish(new WeaponReloadEnded(weaponId, weaponName, completed));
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
            if (feedback != null) Destroy(feedback.Flash);

            if (runActive)
            {
                Teardown();
            }
        }

        private bool ValidateAndLoadConfigs()
        {
            if (playerConfig == null || zombieConfigs == null || zombieConfigs.Length == 0 || roundConfig == null || purchasePointViews == null || purchasePointViews.Length == 0
                || initialWeapons == null || initialWeapons.Length == 0
                || drinkConfigs == null || drinkConfigs.Length == 0
                || upgradeStationConfig == null || mysteryBoxConfig == null || reviveConfig == null || dropConfig == null)
            {
                GameLog.Error(GameLog.Config, "CombatDirector configs missing; run menu ZombieDoomsday/Combat/Generate Combat Scene And Configs");
                return false;
            }

            var assets = new List<RuntimeConfigAsset>
            {
                playerConfig, roundConfig,
                upgradeStationConfig, mysteryBoxConfig, reviveConfig, dropConfig
            };
            if (debugConfig != null)
            {
                assets.Add(debugConfig);
            }

            if (hudTextConfig != null)
            {
                assets.Add(hudTextConfig);
            }
            for (int i = 0; i < zombieConfigs.Length; i++)
            {
                if (zombieConfigs[i] == null)
                {
                    GameLog.Error(GameLog.Config, "CombatDirector zombieConfigs contains null at index " + i);
                    return false;
                }

                assets.Add(zombieConfigs[i]);
            }

            for (int i = 0; i < initialWeapons.Length; i++)
            {
                if (initialWeapons[i] == null)
                {
                    GameLog.Error(GameLog.Config, "CombatDirector initialWeapons contains null at index " + i);
                    return false;
                }

                assets.Add(initialWeapons[i]);
            }

            foreach (var point in purchasePointViews)
            {
                if (point == null || point.WeaponConfig == null)
                {
                    GameLog.Error(GameLog.Config, "Missing weapon purchase point or its weapon config");
                    return false;
                }

                if (!assets.Contains(point.WeaponConfig)) assets.Add(point.WeaponConfig);
            }

            for (int i = 0; i < drinkConfigs.Length; i++)
            {
                if (drinkConfigs[i] == null)
                {
                    GameLog.Error(GameLog.Config, "CombatDirector drinkConfigs contains null at index " + i);
                    return false;
                }

                assets.Add(drinkConfigs[i]);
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
            ReloadZombieConfigs();
            return true;
        }

        /// <summary>
        /// Rebuilds the zombie kind table from the configured ZombieConfigAssets. Called at
        /// startup, before every run (so Inspector edits + Ctrl+R apply) and from the zombie
        /// config Inspector while playing (affects zombies spawned after the change).
        /// </summary>
        public void ReloadZombieConfigs()
        {
            zombieDefs.Clear();
            defaultZombieDef = default;
            if (zombieConfigs == null)
            {
                return;
            }

            bool hasDefault = false;
            for (int i = 0; i < zombieConfigs.Length; i++)
            {
                ZombieConfigAsset config = zombieConfigs[i];
                if (config == null)
                {
                    continue;
                }

                ZombieDefinition definition = config.ToDefinition();
                if (!string.IsNullOrEmpty(definition.Id))
                {
                    zombieDefs[definition.Id] = definition;
                }

                if (!hasDefault)
                {
                    defaultZombieDef = definition;
                    hasDefault = true;
                }
            }
        }

        private ZombieDefinition ResolveZombieDefinition(string typeId)
        {
            ZombieDefinition definition;
            if (!string.IsNullOrEmpty(typeId) && zombieDefs.TryGetValue(typeId, out definition))
            {
                return definition;
            }

            return defaultZombieDef;
        }

        private void BeginRun()
        {
            if (runActive)
            {
                return;
            }

            DestroyBossBarriers();

            // Re-read PlayerConfig and zombie kinds every run so Inspector edits (and Ctrl+R)
            // always use the latest values.
            playerDef = playerConfig.ToDefinition();
            ReloadZombieConfigs();
            reloadActive = false;
            reloadEndCuePublished = false;
            reloadWeaponId = string.Empty;
            reloadWeaponName = string.Empty;
            playerStats = new StatBlock();
            inventory = new WeaponInventory(WeaponInventory.DefaultMaxSlots);
            spread = new WeaponSpread();
            weaponStats = new WeaponStatService(inventory, playerStats);
            upgrades = new WeaponUpgradeRegistry();
            drinks = new DrinkLoadout();
            revives = new ReviveService(reviveConfig.ToDefinition());
            player = new PlayerSurvival(playerDef, playerStats, HandleReviveRequest, revives.InvulnerabilitySeconds);
            player.Reset();

            for (int i = 0; i < initialWeapons.Length && i < inventory.MaxSlots; i++)
            {
                var runtime = new WeaponRuntime(initialWeapons[i].ToDefinition());
                inventory.Add(runtime);
                weaponStats.AttachWeapon(runtime);
            }

            Kills = 0;
            wallet = new EconomyWallet();
            wallet.SetGold(DebugStartingGold);
            rewards = new RewardService(wallet);
            transactions = new TransactionService(wallet);
            PublishWallet();

            foreach (var point in purchasePointViews)
            {
                var config = point.WeaponConfig;
                point.BindLogic(new WeaponPurchasePointLogic(
                    config.ToDefinition(), config.PurchasePrice, config.RefillPrice,
                    inventory, transactions, wallet, runtime => weaponStats.AttachWeapon(runtime)));
            }

            BindDrinkMachines();

            upgradeLogic = new UpgradeStationLogic(upgradeStationConfig.ToDefinition(), inventory, upgrades, transactions, wallet);
            if (upgradeStationViews != null)
            {
                for (int i = 0; i < upgradeStationViews.Length; i++)
                {
                    if (upgradeStationViews[i] != null)
                    {
                        upgradeStationViews[i].Bind(upgradeLogic);
                    }
                }
            }

            random = new SystemRandomSource();
            buffs = new TimedBuffsRuntime();
            dropDef = dropConfig.ToDefinition();
            drops = new DropService(dropDef, random);

            int mysteryViewCount = mysteryBoxViews != null ? mysteryBoxViews.Length : 0;
            mysteryLogics = new MysteryBoxLogic[mysteryViewCount];
            for (int i = 0; i < mysteryViewCount; i++)
            {
                MysteryBoxLogic logic = new MysteryBoxLogic(mysteryBoxConfig.ToDefinition(), inventory, upgrades, weaponStats, transactions, wallet, random);
                mysteryLogics[i] = logic;
                if (mysteryBoxViews[i] != null)
                {
                    mysteryBoxViews[i].Bind(logic);
                }
            }

            activeDrops.Clear();
            toastText = string.Empty;
            toastRemaining = 0f;
            reviveJustTriggered = false;

            BuildMapRuntime();
            BuildBossSpawnLogics();

            if (interactionController != null)
            {
                interactionController.BindForSession();
            }

            roundFlow = new RoundFlow(roundConfig.IntermissionSeconds, roundConfig.ToDefinitions());
            roundFlow.RoundStarted += OnRoundStarted;
            roundFlow.RoundCleared += OnRoundCleared;
            roundFlow.IntermissionStarted += OnIntermissionStarted;

            nextZombieUid = 0;
            if (playerView != null)
            {
                playerView.ResetAt(playerSpawnPosition);
            }

            boardCounts.Clear();
            foreach (var hatch in mapObjects.HatchViews)
                if (hatch != null) boardCounts[hatch.HatchId] = GetHatchBoards(hatch.HatchId);
            runActive = true;
            if (cameraFollow != null)
            {
                cameraFollow.SnapToFocus();
            }

            roundFlow.StartNewSession();
        }

        private void BindDrinkMachines()
        {
            drinkLogics.Clear();
            if (drinkMachineViews != null)
            {
                for (int i = 0; i < drinkMachineViews.Length; i++)
                {
                    if (drinkMachineViews[i] != null)
                    {
                        drinkMachineViews[i].Bind(null);
                    }
                }
            }

            if (drinkConfigs != null)
            {
                for (int i = 0; i < drinkConfigs.Length; i++)
                {
                    DrinkConfigAsset config = drinkConfigs[i];
                    if (config == null)
                    {
                        continue;
                    }

                    DrinkDefinition def = config.ToDefinition();
                    drinkLogics[def.Id] = new DrinkMachineLogic(def, transactions, wallet, drinks, weaponStats);
                }
            }

            if (drinkMachineViews == null)
            {
                return;
            }

            for (int i = 0; i < drinkMachineViews.Length; i++)
            {
                DrinkMachineView view = drinkMachineViews[i];
                if (view == null)
                {
                    continue;
                }

                DrinkMachineLogic logic = null;
                if (!string.IsNullOrEmpty(view.DrinkId))
                {
                    drinkLogics.TryGetValue(view.DrinkId, out logic);
                }

                view.Bind(logic);
            }
        }

        /// <summary>
        /// Discovers the scene door and spawn hatch objects once at startup and registers them
        /// with the MapObjectSystem; scene tilemaps only supply floor/wall data.
        /// </summary>
        private bool BuildMapObjects()
        {
            mapTiles = MapSceneTiles.Capture();
            if (mapTiles == null || !mapTiles.Valid)
            {
                GameLog.Error(GameLog.Config, "no painted floor tilemap found in the scene; add a Grid with Floor and Walls tilemaps");
                return false;
            }

            mapObjects = new MapObjectSystem();
            Physics2D.SyncTransforms();
            string error;
            if (!mapObjects.Discover(mapTiles, runtimeRoot, out error))
            {
                GameLog.Error(GameLog.Config, "map object validation failed: " + error);
                return false;
            }

            HatchExitBarrier.Install(runtimeRoot, playerView, mapObjects.CollectHatchExitWorldCells());
            RebuildInteractables();
            GameLog.Info(
                GameLog.Session,
                "map ready: floorGrid=" + mapTiles.Width + "x" + mapTiles.Height
                + " origin=" + mapTiles.OriginX + "," + mapTiles.OriginY
                + " doors=" + mapObjects.DoorCount + " hatches=" + mapObjects.HatchCount
                + " environment=" + mapTiles.EnvironmentRootCount
                + " obstacleColliders=" + mapTiles.EnvironmentColliderCount
                + " obstacleCells=" + mapTiles.ObstacleCellCount);
            return true;
        }

        /// <summary>
        /// Installs the 2D lighting rig once at startup: dim ambient global light + a warm
        /// point light following the player (bullets and explosions add transient lights).
        /// </summary>
        private void InstallLighting()
        {
            if (lightingRig != null)
            {
                return;
            }

            lightingRig = CombatLightingRig.Install(runtimeRoot, playerView != null ? playerView.transform : null);
        }

        /// <summary>
        /// Finds every BossSpawnZoneView in the active scene once at startup (root objects
        /// and their children, including inactive ones). Zones stay scene-authored; the
        /// director only reads their trigger collider bounds and Spawn Point each run.
        /// </summary>
        private void CollectBossSpawnZones()
        {
            bossSpawnZones.Clear();
            var scene = SceneManager.GetActiveScene();
            if (scene.IsValid())
            {
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i] == null)
                    {
                        continue;
                    }

                    bossSpawnZones.AddRange(roots[i].GetComponentsInChildren<BossSpawnZoneView>(true));
                }
            }

            if (bossSpawnZones.Count > 0)
            {
                GameLog.Info(GameLog.Session, "boss spawn zones discovered: " + bossSpawnZones.Count);
            }
        }

        /// <summary>Builds one fresh trigger rule per discovered zone at the start of every run.</summary>
        private void BuildBossSpawnLogics()
        {
            bossSpawnLogics.Clear();
            if (bossSpawnZones.Count == 0)
            {
                return;
            }

            Physics2D.SyncTransforms();
            for (int i = 0; i < bossSpawnZones.Count; i++)
            {
                BossSpawnZoneView zone = bossSpawnZones[i];
                BossSpawnZoneLogic logic = zone != null ? zone.CreateLogic() : null;
                if (zone != null && logic == null)
                {
                    GameLog.Warning(GameLog.Config, "boss spawn zone '" + zone.name + "' has no sized Collider2D; ignored");
                }

                bossSpawnLogics.Add(logic);
            }
        }

        private void RebuildInteractables()
        {
            if (interactionController == null)
            {
                return;
            }

            var items = new List<InteractableBehaviour>();
            items.AddRange(purchasePointViews);

            if (mapObjects != null)
            {
                items.AddRange(mapObjects.DoorViews);
                for (int i = 0; i < mapObjects.HatchViews.Count; i++)
                {
                    if (mapObjects.HatchViews[i] != null)
                    {
                        items.Add(mapObjects.HatchViews[i]);
                    }
                }
            }

            if (drinkMachineViews != null)
            {
                for (int i = 0; i < drinkMachineViews.Length; i++)
                {
                    if (drinkMachineViews[i] != null)
                    {
                        items.Add(drinkMachineViews[i]);
                    }
                }
            }

            if (upgradeStationViews != null)
            {
                for (int i = 0; i < upgradeStationViews.Length; i++)
                {
                    if (upgradeStationViews[i] != null)
                    {
                        items.Add(upgradeStationViews[i]);
                    }
                }
            }

            if (mysteryBoxViews != null)
            {
                for (int i = 0; i < mysteryBoxViews.Length; i++)
                {
                    if (mysteryBoxViews[i] != null)
                    {
                        items.Add(mysteryBoxViews[i]);
                    }
                }
            }

            interactionController.SetInteractables(items.ToArray());
        }

        private void BuildMapRuntime()
        {
            Vector2Int[] blockedCells = mapObjects.CollectBlockedWorldCells();
            navigation = mapTiles.CreateNavigationGrid(blockedCells);
            if (navigation == null)
            {
                GameLog.Error(GameLog.Config, "navigation grid could not be built from the scene floor tiles");
                return;
            }

            mapObjects.BeginSession(navigation, transactions, wallet, rewards, bus);
            spawnSelector.Clear();
            hatchTearCursors.Clear();
        }

        private void OnBoardsChanged(HatchBoardsChanged e)
        {
            if (!runActive || !boardCounts.TryGetValue(e.HatchId, out int previous) || previous == e.Boards) return;
            boardCounts[e.HatchId] = e.Boards;
            foreach (var hatch in mapObjects.HatchViews)
            {
                if (hatch == null || hatch.HatchId != e.HatchId) continue;
                feedback.Board(hatch.transform.position, e.Boards > previous);
                if (((Vector2)hatch.transform.position - PlayerPosition).sqrMagnitude <= 100f)
                    sounds.Play(e.Boards > previous ? Cue.Repair : Cue.Break, 0.35f);
                break;
            }
        }

        private void Teardown()
        {
            if (!runActive)
            {
                return;
            }

            runActive = false;
            feedback.Clear();
            FinishReload(false);
            DestroyBossBarriers();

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

            for (int i = activeEnemyProjectiles.Count - 1; i >= 0; i--)
            {
                EnemyProjectileView projectile = activeEnemyProjectiles[i];
                if (projectile != null && enemyProjectilePool != null)
                {
                    enemyProjectilePool.Release(projectile);
                }
            }

            activeEnemyProjectiles.Clear();
            spawnRequests.Clear();

            for (int i = activeDrops.Count - 1; i >= 0; i--)
            {
                ActiveDrop drop = activeDrops[i];
                if (drop != null && drop.View != null && dropPool != null)
                {
                    dropPool.Release(drop.View);
                }
            }

            activeDrops.Clear();

            if (interactionController != null)
            {
                interactionController.Clear();
            }

            foreach (var point in purchasePointViews)
            {
                if (point != null) point.BindLogic(null);
            }

            if (drinkMachineViews != null)
            {
                for (int i = 0; i < drinkMachineViews.Length; i++)
                {
                    if (drinkMachineViews[i] != null)
                    {
                        drinkMachineViews[i].Bind(null);
                    }
                }
            }

            if (upgradeStationViews != null)
            {
                for (int i = 0; i < upgradeStationViews.Length; i++)
                {
                    if (upgradeStationViews[i] != null)
                    {
                        upgradeStationViews[i].Bind(null);
                    }
                }
            }

            if (mysteryBoxViews != null)
            {
                for (int i = 0; i < mysteryBoxViews.Length; i++)
                {
                    if (mysteryBoxViews[i] != null)
                    {
                        mysteryBoxViews[i].Bind(null);
                    }
                }
            }

            if (mapObjects != null)
            {
                mapObjects.EndSession();
            }

            drinkLogics.Clear();
            spawnSelector.Clear();
            hatchTearCursors.Clear();
            bossSpawnLogics.Clear();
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
            weaponStats = null;
            upgrades = null;
            drinks = null;
            revives = null;
            upgradeLogic = null;
            mysteryLogics = new MysteryBoxLogic[0];
            buffs = null;
            drops = null;
            dropDef = default;
            random = null;
            toastText = string.Empty;
            toastRemaining = 0f;
            reviveJustTriggered = false;
            GameLog.Info(GameLog.Cleanup, "combat world torn down, active zombies=0 active bullets=0");
        }

        private void OnRoundStarted(int round)
        {
            // FixedRound (special) doors open automatically when their round starts; do this
            // before the hatch snapshot so their linked hatches can join this round already.
            if (mapObjects != null)
            {
                mapObjects.NotifyRoundStarted(round);
            }

            // Doors unlock immediately. Freeze eligible hatches for this round only.
            if (mapObjects != null && roundFlow != null)
            {
                spawnSelector.BeginRound(
                    mapObjects.HatchDefinitions,
                    mapObjects.UnlockedHatchIds,
                    roundFlow.CurrentDefinition.AllowedHatchIds);
            }

            bus.Publish(new RoundStarted(round));

            if (revives != null)
            {
                int granted = revives.OnRoundStarted(round);
                if (granted > 0)
                {
                    bus.Publish(new ReviveGranted(round, revives.Available));
                    ShowToastFormat(HudText.ToastReviveGranted, HudTextConfigAsset.DefaultToastReviveGranted, revives.Available);
                }
            }
        }

        private void OnRoundCleared(int round)
        {
            bus.Publish(new RoundCleared(round));
        }

        private void OnIntermissionStarted(int nextRound, float seconds)
        {
            // Entering an intermission (round cleared, including the rest before round 1)
            // tops the player back up to full health.
            if (player != null && !player.IsDead)
            {
                player.RestoreFullHealth();
            }

            bus.Publish(new IntermissionStarted(nextRound, seconds));
        }

        private void PublishWallet()
        {
            if (wallet != null)
            {
                bus.Publish(new WalletChanged(wallet.Score, wallet.Gold));
            }
        }

        private void HandlePurchaseFeedback(InteractableBehaviour target, int cost)
        {
            if (target == null)
            {
                return;
            }

            var drinkView = target as DrinkMachineView;
            if (drinkView != null)
            {
                sounds.Play(Cue.Buy);
                string name = drinkView.DrinkName;
                if (bus != null)
                {
                    bus.Publish(new DrinkPurchased(drinkView.DrinkId, name, cost));
                }

                HudTextConfigAsset texts = HudText;
                ShowToast(string.IsNullOrEmpty(name)
                    ? texts.ToastDrinkAcquiredFallback
                    : HudTextConfigAsset.Fill(texts.ToastDrinkAcquired, HudTextConfigAsset.DefaultToastDrinkAcquired, name));
                return;
            }

            if (target as UpgradeStationView != null)
            {
                if (bus != null)
                {
                    bus.Publish(new WeaponUpgraded(WeaponName, false, 0));
                }

                ShowToast(HudText.ToastWeaponUpgraded);
                return;
            }

            var weaponPoint = target as WeaponPurchasePointView;
            if (weaponPoint != null)
            {
                if (weaponPoint.LastInteractionWasRefill && bus != null)
                {
                    bus.Publish(new AmmoRefilled(weaponPoint.OfferLabel));
                }
                else if (!weaponPoint.LastInteractionWasRefill)
                {
                    sounds.Play(Cue.Buy);
                }

                return;
            }

            var mysteryView = target as MysteryBoxView;
            if (mysteryView != null)
            {
                mysteryView.RefreshVisuals();
                ShowToast(HudText.ToastMysteryOpening);
            }
        }

        private void HandleMysteryCompleted(MysteryBoxLogic completedLogic, MysteryBoxView view)
        {
            if (completedLogic == null)
            {
                return;
            }

            MysteryBoxResult result = completedLogic.LastResult;
            if (view != null)
            {
                view.RefreshVisuals();
            }

            if (result.Type == MysteryBoxResultType.None)
            {
                return;
            }

            if (bus != null)
            {
                bus.Publish(new MysteryBoxOpened(
                    result.WeaponName,
                    result.Type == MysteryBoxResultType.NewWeapon,
                    result.MysteryStacks));

                if (result.Type == MysteryBoxResultType.DuplicateUpgrade)
                {
                    bus.Publish(new WeaponUpgraded(result.WeaponName, true, result.MysteryStacks));
                }
            }

            if (result.Type == MysteryBoxResultType.NewWeapon)
            {
                ShowToastFormat(HudText.ToastMysteryGotWeapon, HudTextConfigAsset.DefaultToastMysteryGotWeapon, result.WeaponName);
            }
            else
            {
                ShowToastFormat(HudText.ToastMysteryUpgraded, HudTextConfigAsset.DefaultToastMysteryUpgraded, result.WeaponName, result.MysteryStacks);
            }
        }

        private void ShowToast(string message)
        {
            toastText = message ?? string.Empty;
            toastRemaining = ToastSeconds;
        }

        /// <summary>Builds a toast from the HUD text config template (falls back to English defaults).</summary>
        private void ShowToastFormat(string template, string fallback, params object[] args)
        {
            ShowToast(HudTextConfigAsset.Fill(template, fallback, args));
        }

        // ------------------------------------------------------------ drops / timed buffs

        private void HandleBuffExpiry(TimedBuffExpiry expired)
        {
            if (expired == TimedBuffExpiry.None)
            {
                return;
            }

            if ((expired & TimedBuffExpiry.DoubleDamage) != 0)
            {
                if (weaponStats != null)
                {
                    weaponStats.RemoveGlobalSource(DoubleDamageSourceId);
                }

                if (bus != null)
                {
                    bus.Publish(new BuffExpired(DropKind.DoubleDamage));
                }

                ShowToast(HudText.ToastDoubleDamageEnded);
            }

            if ((expired & TimedBuffExpiry.InfiniteAmmo) != 0)
            {
                if (bus != null)
                {
                    bus.Publish(new BuffExpired(DropKind.InfiniteAmmo));
                }

                ShowToast(HudText.ToastInfiniteAmmoEnded);
            }
        }

        private void TryDropLoot(Vector2 position)
        {
            if (drops == null || dropPool == null || dropPrefab == null)
            {
                return;
            }

            DropKind kind = drops.Roll();
            if (kind == DropKind.None)
            {
                return;
            }

            DropView view = dropPool.Get();
            view.Activate(kind, position);
            activeDrops.Add(new ActiveDrop
            {
                View = view,
                Kind = kind,
                Remaining = dropDef.DropLifetimeSeconds
            });

            if (bus != null)
            {
                bus.Publish(new DropSpawned(kind, position));
            }
        }

        private void TickDrops(float deltaTime)
        {
            if (activeDrops.Count == 0)
            {
                return;
            }

            float pickupSqr = dropDef.PickupRadius * dropDef.PickupRadius;
            for (int i = activeDrops.Count - 1; i >= 0; i--)
            {
                ActiveDrop drop = activeDrops[i];
                drop.Remaining -= deltaTime;

                bool picked = false;
                Vector2 dropPosition = playerView != null ? playerView.Position : Vector2.zero;
                if (playerView != null && drop.View != null)
                {
                    dropPosition = drop.View.Position;
                    Vector2 delta = dropPosition - playerView.Position;
                    picked = delta.sqrMagnitude <= pickupSqr;
                }

                if (picked)
                {
                    DropKind kind = drop.Kind;
                    RemoveDropAt(i);
                    ApplyDropPickup(kind);
                    if (bus != null)
                    {
                        feedback.Reward(dropPosition, true);
                        bus.Publish(new DropPickedUp(kind, dropPosition));
                    }
                }
                else if (drop.Remaining <= 0f)
                {
                    RemoveDropAt(i);
                }
            }
        }

        private void RemoveDropAt(int index)
        {
            ActiveDrop drop = activeDrops[index];
            activeDrops.RemoveAt(index);
            if (drop.View != null && dropPool != null)
            {
                dropPool.Release(drop.View);
            }
        }

        private void ApplyDropPickup(DropKind kind)
        {
            if (kind == DropKind.None)
            {
                return;
            }

            switch (kind)
            {
                case DropKind.DoubleDamage:
                    bool first = buffs != null && !buffs.DoubleDamageActive;
                    if (buffs != null)
                    {
                        buffs.ApplyDoubleDamage(dropDef.DoubleDamageSeconds);
                    }

                    if (first && weaponStats != null)
                    {
                        weaponStats.AddGlobalSource(
                            DoubleDamageSourceId,
                            new[] { new StatModifier(StatId.WeaponDamage, ModifierOp.Multiply, dropDef.DoubleDamageMultiplier) });
                    }

                    if (bus != null)
                    {
                        bus.Publish(new BuffApplied(kind, dropDef.DoubleDamageSeconds));
                    }

                    ShowToast(HudText.ToastDoubleDamageDrop);
                    break;
                case DropKind.InfiniteAmmo:
                    if (buffs != null)
                    {
                        buffs.ApplyInfiniteAmmo(dropDef.InfiniteAmmoSeconds);
                    }

                    if (bus != null)
                    {
                        bus.Publish(new BuffApplied(kind, dropDef.InfiniteAmmoSeconds));
                    }

                    ShowToast(HudText.ToastInfiniteAmmoDrop);
                    break;
                case DropKind.AmmoRefill:
                    inventory?.RefillAllAmmo();
                    if (bus != null)
                    {
                        bus.Publish(new AmmoRefilled());
                    }

                    ShowToast(HudText.ToastAmmoRefilled);
                    break;
            }
        }

        // ------------------------------------------------------------ revive / combat

        private bool HandleReviveRequest()
        {
            if (revives != null && revives.TryConsume())
            {
                reviveJustTriggered = true;
                return true;
            }

            return false;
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

            Vector2 muzzle = origin + aimDir * weapon.Definition.MuzzleOffset;
            float halfAngle = spread.HalfAngle(weapon.Definition);
            int pelletCount = weapon.Definition.PelletCount;
            if (pelletCount <= 1)
            {
                float deviation = Random.Range(-halfAngle, halfAngle);
                Vector2 shotDir = Quaternion.Euler(0f, 0f, deviation) * aimDir;
                SpawnBullet(muzzle, shotDir, weapon);
            }
            else
            {
                // Shotgun: spread the pellets evenly across the cone and add a little jitter
                // so the pattern feels organic without collapsing into a single clump.
                float spacing = halfAngle > 0f ? (2f * halfAngle) / pelletCount : 0f;
                float jitterRange = spacing * 0.25f;
                for (int i = 0; i < pelletCount; i++)
                {
                    float baseDeviation = -halfAngle + spacing * (i + 0.5f);
                    float deviation = baseDeviation + (jitterRange > 0f ? Random.Range(-jitterRange, jitterRange) : 0f);
                    Vector2 shotDir = Quaternion.Euler(0f, 0f, deviation) * aimDir;
                    SpawnBullet(muzzle, shotDir, weapon);
                }
            }

            string weaponId = weapon.Definition.WeaponId;
            feedback.Fire(muzzle, aimDir, weaponId);
            playerView.Kick(weaponId);
        }

        private void SpawnZombie(RoundDefinition round, SpawnRequest request)
        {
            if (zombiePool == null || zombiePrefab == null || playerView == null || navigation == null)
            {
                return;
            }

            HatchDefinition hatchDef;
            if (!string.IsNullOrEmpty(request.HatchId) && spawnSelector.TryGetById(request.HatchId, out hatchDef))
            {
                // Fixed hatch override from the round configuration.
            }
            else if (!spawnSelector.TryGetNext(out hatchDef))
            {
                return;
            }

            HatchBoardRuntime hatchRuntime = null;
            if (mapObjects != null)
            {
                mapObjects.TryGetHatchRuntime(hatchDef.Id, out hatchRuntime);
            }

            ZombieDefinition definition = ResolveZombieDefinition(request.ZombieTypeId);
            long spawnUid = ++nextZombieUid;
            int tearSlot = PickTearSlot(hatchDef.Id);
            Vector2 exitCenter = navigation.CellCenter(hatchDef.ExitCell.x, hatchDef.ExitCell.y);
            Vector2 tearSpot = HatchTearSlots.PositionFor(hatchDef.TearPosition, exitCenter, hatchDef.SpawnPosition, tearSlot);
            var jitter = new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(-0.15f, 0.15f));
            ZombieView view = zombiePool.Get();
            view.Activate(
                definition,
                round.HealthMultiplier,
                round.SpeedMultiplier,
                hatchDef.SpawnPosition + jitter,
                tearSpot,
                hatchRuntime,
                navigation,
                spawnUid,
                hatchDef.Id,
                tearSlot,
                playerView,
                root.Clock,
                HandleZombieDamaged,
                HandleZombieAttack,
                SpawnEnemyProjectile,
                ExplodeZombie);
            activeZombies.Add(view);
        }

        /// <summary>
        /// Spawns a boss at a zone's Spawn Point (no hatch, no boards: the boss starts in
        /// Moving mode and paths straight to the player). While a round is in combat the
        /// boss joins its alive counter, so the round cannot clear before the boss dies.
        /// </summary>
        private void SpawnBoss(BossSpawnZoneView zone, BossSpawnZoneLogic zoneLogic)
        {
            if (zone == null || zoneLogic == null || zombiePool == null || zombiePrefab == null
                || playerView == null || navigation == null || root == null)
            {
                return;
            }

            ZombieDefinition definition = ResolveZombieDefinition(zone.BossTypeId);
            if (definition.Mechanic != ZombieMechanicKind.Boss)
            {
                GameLog.Warning(
                    GameLog.Config,
                    "boss spawn zone '" + zone.name + "': zombie type '" + zone.BossTypeId + "' is not a Boss kind; spawning anyway");
            }

            RoundDefinition round = roundFlow != null ? roundFlow.CurrentDefinition : new RoundDefinition(1, 1f, 1, 1f, 1f);
            Vector2 spawnPosition = zoneLogic.SpawnPoint;
            long spawnUid = ++nextZombieUid;
            bool counted = roundFlow != null && roundFlow.NotifyExternalSpawn();
            ZombieView view = zombiePool.Get();
            view.Activate(
                definition,
                round.HealthMultiplier,
                round.SpeedMultiplier,
                spawnPosition,
                spawnPosition,
                null,
                navigation,
                spawnUid,
                string.Empty,
                0,
                playerView,
                root.Clock,
                HandleZombieDamaged,
                HandleZombieAttack,
                SpawnEnemyProjectile,
                HandleBossExplosion,
                counted);
            activeZombies.Add(view);

            Rect barrierArea;
            if (zone.TryGetBarrierArea(out barrierArea))
            {
                GameObject barrier = BossArenaBarrier.Create(runtimeRoot, barrierArea);
                if (barrier != null)
                {
                    bossBarriers[spawnUid] = barrier;
                    GameLog.Info(
                        GameLog.Session,
                        "boss arena barrier raised at " + barrierArea.center.x.ToString("0.0") + "," + barrierArea.center.y.ToString("0.0"));
                }
            }

            bus?.Publish(new BossSpawned(definition.Id, spawnPosition));
            GameLog.Info(
                GameLog.Session,
                "boss spawned: " + definition.Id + " at " + spawnPosition.x.ToString("0.0") + "," + spawnPosition.y.ToString("0.0")
                + " zone=" + zone.name + " countedInRound=" + counted);
            if (cameraFollow != null)
            {
                cameraFollow.Shake(0.2f, 0.3f);
            }

            ShowToast(HudText.ToastBossSpawned);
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

            BulletView bullet = bulletPool.Get();
            bullet.Launch(
                origin,
                direction,
                weapon.Definition.BulletSpeed,
                weapon.Damage,
                weapon.Definition.BulletLifetimeSeconds,
                root.Clock,
                HandleBulletDespawn);
            activeBullets.Add(bullet);
        }

        private void HandleZombieDamaged(ZombieView view)
        {
            if (!runActive || view == null) return;
            bus.Publish(new ZombieHit(view.Position, view.IsMutant, !view.IsAlive));
            if (view.IsAlive)
            {
                rewards.GrantHit();
                if (hud != null) hud.ShowScore(view.Position, RewardService.HitReward, false);
                PublishWallet();
                return;
            }

            if (!activeZombies.Remove(view))
            {
                return;
            }

            Vector2 position = view.Position;
            long spawnUid = view.SpawnUid;
            int killScore = view.KillScore;
            int killGold = view.KillGold;
            float explosionRadius = view.ExplosionRadius;
            float explosionDamage = view.ExplosionDamage;
            bool countsTowardRound = view.CountsTowardRound;
            bool isBoss = view.IsBoss;
            Kills++;
            feedback.Death(position, view.IsMutant);
            zombiePool?.Release(view);

            int round = roundFlow != null ? roundFlow.RoundNumber : 1;
            bus.Publish(new ZombieKilled(position, round));
            if (isBoss)
            {
                bus.Publish(new BossDefeated(position, round));
            }

            if (rewards != null)
            {
                RewardOutcome outcome = rewards.TryGrant("kill:" + spawnUid,
                    killScore + RewardService.HitReward, killGold + RewardService.HitReward);
                if (outcome.Granted)
                {
                    if (hud != null) hud.ShowScore(position, outcome.ScoreAmount, true);
                    PublishWallet();
                }
            }

            TryDropLoot(position);
            if (countsTowardRound)
            {
                roundFlow?.NotifyZombieDied();
            }

            if (isBoss)
            {
                RemoveBossBarrier(spawnUid);
            }

            if (explosionRadius > 0f && explosionDamage > 0f)
            {
                ExplodeZombie(position, explosionRadius, explosionDamage);
            }
        }

        /// <summary>
        /// Area explosion: particle burst + light camera shake, then constant area damage to
        /// the player when inside the radius. Used by the exploder's death explosion;
        /// the boss explode skill uses <see cref="ExplodeBoss"/> with its bigger blast FX.
        /// </summary>
        private void ExplodeZombie(Vector2 position, float radius, float damage)
        {
            ZombieExplosionFx.Play(position, radius);
            if ((position - PlayerPosition).sqrMagnitude <= 225f) sounds.Play(Cue.Blast);
            if (cameraFollow != null)
            {
                cameraFollow.Shake(0.22f, 0.24f);
            }

            ApplyExplosionDamage(position, radius, damage);
        }

        /// <summary>
        /// Boss explode skill blast: radius-scaled layered FX (flash, fireball, sparks, smoke,
        /// shockwave rings, scorch) and a much stronger camera shake than the exploder's,
        /// followed by the same constant area damage rule.
        /// </summary>
        private void ExplodeBoss(Vector2 position, float radius, float damage)
        {
            ZombieExplosionFx.PlayBoss(position, radius);
            if (cameraFollow != null)
            {
                cameraFollow.Shake(0.65f, 0.6f);
            }

            ApplyExplosionDamage(position, radius, damage);
        }

        private void ApplyExplosionDamage(Vector2 position, float radius, float damage)
        {
            if (playerView == null)
            {
                return;
            }

            float dealt;
            if (ZombieExplosionRules.TryGetPlayerDamage(radius, damage, position, playerView.Position, out dealt))
            {
                ApplyPlayerDamage(dealt);
            }
        }

        /// <summary>
        /// Boss explode skill hook: the blast itself (boss-scaled FX + stronger shake + area
        /// damage) followed by two zombies of random non-boss kinds around the blast point.
        /// </summary>
        private void HandleBossExplosion(Vector2 position, float radius, float damage)
        {
            ExplodeBoss(position, radius, damage);
            SpawnBossExplosionSummons(position);
        }

        /// <summary>
        /// Spawns <see cref="BossExplosionSummons.Count"/> random non-boss zombies on walkable
        /// cells around the blast. While a round is in combat they join its alive counter
        /// (same rule as the boss), so the round cannot clear before they are killed too.
        /// </summary>
        private void SpawnBossExplosionSummons(Vector2 center)
        {
            if (zombiePool == null || zombiePrefab == null || playerView == null || navigation == null || root == null)
            {
                return;
            }

            var candidates = new List<ZombieDefinition>(zombieDefs.Values);
            string[] typeIds = BossExplosionSummons.PickTypeIds(candidates, random);
            if (typeIds.Length == 0)
            {
                GameLog.Warning(GameLog.Config, "boss explosion summon skipped: no non-boss zombie kinds configured");
                return;
            }

            Vector2[] positions = BossExplosionSummons.PickSpawnPositions(
                center,
                typeIds.Length,
                p =>
                {
                    Vector2Int cell = navigation.WorldToCell(p);
                    return navigation.IsWalkable(cell.x, cell.y);
                },
                random);
            RoundDefinition round = roundFlow != null ? roundFlow.CurrentDefinition : new RoundDefinition(1, 1f, 1, 1f, 1f);
            for (int i = 0; i < typeIds.Length && i < positions.Length; i++)
            {
                ZombieDefinition definition = ResolveZombieDefinition(typeIds[i]);
                long spawnUid = ++nextZombieUid;
                bool counted = roundFlow != null && roundFlow.NotifyExternalSpawn();
                ZombieView view = zombiePool.Get();
                view.Activate(
                    definition,
                    round.HealthMultiplier,
                    round.SpeedMultiplier,
                    positions[i],
                    positions[i],
                    null,
                    navigation,
                    spawnUid,
                    string.Empty,
                    0,
                    playerView,
                    root.Clock,
                    HandleZombieDamaged,
                    HandleZombieAttack,
                    SpawnEnemyProjectile,
                    ExplodeZombie,
                    counted);
                activeZombies.Add(view);
            }

            GameLog.Info(GameLog.Session, "boss explosion summoned " + typeIds.Length + " zombie(s): " + string.Join(",", typeIds));
        }

        private void RemoveBossBarrier(long bossSpawnUid)
        {
            GameObject barrier;
            if (!bossBarriers.TryGetValue(bossSpawnUid, out barrier))
            {
                return;
            }

            bossBarriers.Remove(bossSpawnUid);
            if (barrier != null)
            {
                Destroy(barrier);
            }

            GameLog.Info(GameLog.Session, "boss arena barrier removed");
        }

        private void DestroyBossBarriers()
        {
            foreach (var pair in bossBarriers)
            {
                if (pair.Value != null)
                {
                    Destroy(pair.Value);
                }
            }

            bossBarriers.Clear();
        }

        private void HandleZombieAttack(float damage)
        {
            ApplyPlayerDamage(damage);
        }

        private void HandleEnemyProjectileHitPlayer(float damage)
        {
            ApplyPlayerDamage(damage);
        }

        private void ApplyPlayerDamage(float damage)
        {
            if (player == null || !runActive)
            {
                return;
            }

            reviveJustTriggered = false;
            DamageOutcome outcome = player.TakeDamage(damage);
            if (outcome == DamageOutcome.Ignored)
            {
                return;
            }

            if (interactionController != null)
            {
                interactionController.CancelHold();
            }

            feedback.Hurt(PlayerPosition, reviveJustTriggered);
            bus.Publish(new PlayerDamaged(player.Health, player.MaxHealth));
            if (reviveJustTriggered)
            {
                reviveJustTriggered = false;
                int remaining = revives != null ? revives.Available : 0;
                bus.Publish(new PlayerRevived(player.Health, remaining));
                ShowToastFormat(HudText.ToastRevived, HudTextConfigAsset.DefaultToastRevived, remaining);
            }

            if (outcome == DamageOutcome.Died)
            {
                int round = roundFlow != null ? roundFlow.RoundNumber : 1;
                bus.Publish(new PlayerDied(round));
                if (root != null && root.Session != null)
                {
                    root.Session.EndSession("playerDeath");
                }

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

        // ------------------------------------------------------------ hostile projectiles (ranged zombies)

        private void SpawnEnemyProjectile(Vector2 origin, Vector2 direction, float speed, float damage, float lifetime)
        {
            if (enemyProjectilePool == null || playerView == null || root == null)
            {
                return;
            }

            EnemyProjectileView projectile = enemyProjectilePool.Get();
            projectile.Launch(
                origin,
                direction,
                speed,
                damage,
                lifetime,
                playerView,
                root.Clock,
                HandleEnemyProjectileHitPlayer,
                HandleEnemyProjectileDespawn);
            activeEnemyProjectiles.Add(projectile);
        }

        private void HandleEnemyProjectileDespawn(EnemyProjectileView projectile)
        {
            if (projectile == null)
            {
                return;
            }

            if (activeEnemyProjectiles.Remove(projectile) && enemyProjectilePool != null)
            {
                enemyProjectilePool.Release(projectile);
            }
        }

        private static EnemyProjectileView CreateFallbackEnemyProjectile()
        {
            var go = new GameObject("EnemyProjectileFallback");
            var view = go.AddComponent<EnemyProjectileView>();
            go.SetActive(false);
            return view;
        }

        private EnemyProjectileView CreateEnemyProjectile()
        {
            EnemyProjectileView view = Instantiate(enemyProjectilePrefab, runtimeRoot);
            view.gameObject.SetActive(false);
            return view;
        }

        private void OnEnemyProjectileGet(EnemyProjectileView view)
        {
            view.gameObject.SetActive(true);
        }

        private void OnEnemyProjectileRelease(EnemyProjectileView view)
        {
            view.Stop();
            view.gameObject.SetActive(false);
        }

        private ZombieView CreateZombie()
        {
            ZombieView view = Instantiate(zombiePrefab, runtimeRoot);
            view.HitMaterial = feedback.Flash;
            view.Sounds = sounds;
            feedback.AddShadow(view.transform);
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
            view.Bind(feedback);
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

        private DropView CreateDrop()
        {
            DropView view = Instantiate(dropPrefab, runtimeRoot);
            view.gameObject.SetActive(false);
            return view;
        }

        private void OnDropGet(DropView view)
        {
            view.gameObject.SetActive(true);
        }

        private void OnDropRelease(DropView view)
        {
            if (view != null)
            {
                view.Deactivate();
            }
        }
    }
}
