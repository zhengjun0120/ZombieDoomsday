// @trace DR-127 DR-128 DR-129 DR-130 DR-33(继承) SYS-01 SYS-05 SYS-07
namespace ZombieDoomsday.EditorTools
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.Tilemaps;
    using UnityEngine.UI;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Config;
    using ZombieDoomsday.DebugUI;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Drinks;
    using ZombieDoomsday.Gameplay.Drops;
    using ZombieDoomsday.Gameplay.Economy;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Map;
    using ZombieDoomsday.Gameplay.MysteryBox;
    using ZombieDoomsday.Gameplay.Player;
    using ZombieDoomsday.Gameplay.Rounds;
    using ZombieDoomsday.Gameplay.Stats;
    using ZombieDoomsday.Gameplay.Upgrades;
    using ZombieDoomsday.Gameplay.Weapons;
    using ZombieDoomsday.Gameplay.Zombies;
    using ZombieDoomsday.Input;
    using ZombieDoomsday.Session;

    /// <summary>
    /// One-click builder for the combat + map-defense scene: ensures placeholder config
    /// assets, generates Zombie/Bullet/Drop prefabs and Combat.unity with base map tiles,
    /// doors and spawn hatches as ordinary scene objects (DoorView / SpawnHatchView with
    /// their own colliders, sprites and tuning fields), player, HUDs, facilities and
    /// CombatDirector wiring. At runtime MapObjectSystem discovers those scene objects;
    /// nothing is generated from config coordinates. Does not touch P0 prototype files or Bootstrap.
    /// </summary>
    public static class CombatSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Combat.unity";
        private const string ConfigsFolder = "Assets/Configs";
        private const string PrefabFolder = "Assets/Prefabs/Combat";

        private const string SessionConfigPath = ConfigsFolder + "/SessionConfig.asset";
        private const string InputConfigPath = ConfigsFolder + "/InputConfig.asset";
        private const string PlayerConfigPath = ConfigsFolder + "/PlayerConfig.asset";
        private const string WeaponConfigPath = ConfigsFolder + "/WeaponPistolConfig.asset";
        private const string RifleConfigPath = ConfigsFolder + "/WeaponRifleConfig.asset";
        private const string ZombieConfigPath = ConfigsFolder + "/ZombieNormalConfig.asset";
        private const string ZombieMutantConfigPath = ConfigsFolder + "/ZombieMutantConfig.asset";
        private const string RoundConfigPath = ConfigsFolder + "/RoundConfig.asset";

        private const string DrinkHealthConfigPath = ConfigsFolder + "/DrinkHealthConfig.asset";
        private const string DrinkFireRateConfigPath = ConfigsFolder + "/DrinkFireRateConfig.asset";
        private const string DrinkReloadConfigPath = ConfigsFolder + "/DrinkReloadConfig.asset";
        private const string DrinkMoveSpeedConfigPath = ConfigsFolder + "/DrinkMoveSpeedConfig.asset";
        private const string DrinkDamageConfigPath = ConfigsFolder + "/DrinkDamageConfig.asset";
        private const string UpgradeStationConfigPath = ConfigsFolder + "/UpgradeStationConfig.asset";
        private const string MysteryBoxConfigPath = ConfigsFolder + "/MysteryBoxConfig.asset";
        private const string ReviveConfigPath = ConfigsFolder + "/ReviveConfig.asset";
        private const string DropConfigPath = ConfigsFolder + "/DropConfig.asset";
        private const string DebugConfigPath = ConfigsFolder + "/DebugConfig.asset";
        private const string HudTextConfigPath = ConfigsFolder + "/HudTextConfig.asset";

        private const string ArtP0 = "Assets/Art/P0";

        // Grid (tile cells cover world [c, c+1), centres at c + 0.5).
        private const int GridOriginX = -16;
        private const int GridOriginY = -8;
        private const int GridWidth = 48;
        private const int GridHeight = 16;

        // Seed layout used by the generator menu: fixed rooms A/B with one door gap
        // (cells (12,-1),(12,0)) and four boarded hatches (two per room). Doors and hatches
        // are generated as ordinary scene objects (DoorView / SpawnHatchView); move, duplicate
        // or re-link them in the scene freely - the runtime reads the objects, not coordinates.
        private const string SeedDoorId = "door_a_b";
        private const string SeedDoorLabel = "A-B Door";
        private const int SeedDoorOpenRound = 2;
        private static readonly Vector2 SeedDoorCenter = new Vector2(12.5f, 0f);
        private static readonly Vector2 SeedDoorSize = new Vector2(1f, 2f);

        private static readonly string[] SeedHatchIds = { "hatch_a_1", "hatch_a_2", "hatch_b_1", "hatch_b_2" };
        private static readonly string[] SeedHatchLinkedDoorIds = { "", "", SeedDoorId, SeedDoorId };
        private static readonly Vector2Int[] SeedHatchExitCells = { new Vector2Int(-13, 2), new Vector2Int(-13, -3), new Vector2Int(29, 2), new Vector2Int(29, -3) };
        private static readonly Vector2Int[] SeedDoorCells = { new Vector2Int(12, -1), new Vector2Int(12, 0) };

        // Growth facilities in area A (world positions; facilities carry no colliders).
        private static readonly string[] DrinkIds = { "drink.health", "drink.fire_rate", "drink.reload", "drink.move_speed", "drink.damage" };
        private static readonly string[] DrinkMachineNames = { "DrinkMachine_Health", "DrinkMachine_FireRate", "DrinkMachine_Reload", "DrinkMachine_MoveSpeed", "DrinkMachine_Damage" };
        private static readonly string[] DrinkMachineArtFiles = { "fac_drink_health.png", "fac_drink_quick.png", "fac_drink_reload.png", "fac_drink_move.png", "fac_drink_damage.png" };
        private static readonly Vector2[] DrinkMachinePositions = { new Vector2(-9.5f, 4.6f), new Vector2(-5.5f, 4.6f), new Vector2(-1.5f, 4.6f), new Vector2(2.5f, 4.6f), new Vector2(6.5f, 4.6f) };
        private static readonly Color[] DrinkMachineColors =
        {
            new Color(0.85f, 0.3f, 0.3f, 1f),
            new Color(0.95f, 0.65f, 0.2f, 1f),
            new Color(0.25f, 0.75f, 0.8f, 1f),
            new Color(0.3f, 0.8f, 0.45f, 1f),
            new Color(0.75f, 0.3f, 0.8f, 1f)
        };
        private static readonly Vector2 UpgradeStationPosition = new Vector2(4.5f, -4.6f);
        private static readonly Vector2 MysteryBoxPosition = new Vector2(8.5f, -4.6f);

        private sealed class BuildInputs
        {
            public SessionConfigAsset sessionConfig;
            public InputConfigAsset inputConfig;
            public PlayerConfigAsset playerConfig;
            public WeaponConfigAsset weaponConfig;
            public WeaponConfigAsset rifleConfig;
            public ZombieConfigAsset[] zombieConfigs;
            public RoundConfigAsset roundConfig;
            public DrinkConfigAsset[] drinkConfigs;
            public UpgradeStationConfigAsset upgradeStationConfig;
            public MysteryBoxConfigAsset mysteryBoxConfig;
            public ReviveConfigAsset reviveConfig;
            public DropConfigAsset dropConfig;
            public DebugConfigAsset debugConfig;
            public HudTextConfigAsset hudTextConfig;
            public Sprite playerIdle;
            public Sprite[] playerWalk;
            public ZombieView zombiePrefab;
            public BulletView bulletPrefab;
            public EnemyProjectileView enemyProjectilePrefab;
            public DropView dropPrefab;
            public Sprite buyPointSprite;
            public Sprite doorClosed;
            public Sprite doorOpen;
            public Sprite hatchClosed;
            public Sprite hatchOpen;
            public Sprite plankSprite;
            public Sprite[] drinkSprites;
            public Sprite upgradeSprite;
            public Sprite mysteryClosed;
            public Sprite mysteryOpen;
            public Sprite[] mysterySpin;
            public Sprite dropDoubleDamageSprite;
            public Sprite dropInfiniteAmmoSprite;
            public Sprite dropAmmoRefillSprite;
            public Tile floorTile;
            public Tile wallTile;
        }

        [MenuItem("ZombieDoomsday/Combat/Generate Combat Scene And Configs")]
        public static void GenerateAll()
        {
            var sessionConfig = EnsureSessionConfig();
            var inputConfig = EnsureInputConfig();
            var playerConfig = EnsureAsset<PlayerConfigAsset>(PlayerConfigPath, "player.base");
            var weaponConfig = EnsureAsset<WeaponConfigAsset>(WeaponConfigPath, "weapon.pistol");
            var rifleConfig = EnsureRifleConfig();
            var zombieConfigs = new ZombieConfigAsset[]
            {
                EnsureMeleeZombieConfig(ZombieConfigPath, "zombie.normal", "普通僵尸", 50f, 1.8f, 50, 50, 10f, 0.85f, 1f),
                EnsureRangedZombieConfig(ZombieMutantConfigPath, "zombie.mutant", "变异僵尸", 80f, 1.5f, 80, 80, 12f, 7f, 2f, 4f, 8f, 3f)
            };
            var roundConfig = EnsureRoundConfig();
            var drinkConfigs = new[]
            {
                EnsureDrinkConfig(DrinkHealthConfigPath, DrinkIds[0], "生命饮料", DrinkKind.MaxHealth, 300, StatId.PlayerMaxHealth, ModifierOp.Multiply, 1.25f),
                EnsureDrinkConfig(DrinkFireRateConfigPath, DrinkIds[1], "射速饮料", DrinkKind.FireInterval, 350, StatId.WeaponFireInterval, ModifierOp.Multiply, 0.85f),
                EnsureDrinkConfig(DrinkReloadConfigPath, DrinkIds[2], "换弹饮料", DrinkKind.ReloadTime, 300, StatId.WeaponReloadTime, ModifierOp.Multiply, 0.8f),
                EnsureDrinkConfig(DrinkMoveSpeedConfigPath, DrinkIds[3], "移速饮料", DrinkKind.MoveSpeed, 250, StatId.PlayerMoveSpeed, ModifierOp.Multiply, 1.12f),
                EnsureDrinkConfig(DrinkDamageConfigPath, DrinkIds[4], "伤害饮料", DrinkKind.Damage, 400, StatId.WeaponDamage, ModifierOp.Multiply, 1.2f)
            };
            var upgradeStationConfig = EnsureUpgradeStationConfig();
            var mysteryBoxConfig = EnsureMysteryBoxConfig(weaponConfig, rifleConfig);
            var reviveConfig = EnsureReviveConfig();
            var dropConfig = EnsureDropConfig();
            var debugConfig = EnsureDebugConfig();
            var hudTextConfig = EnsureHudTextConfig();

            Sprite playerIdle = LoadSingleSprite(ArtP0 + "/Characters/chr_player_idle_up.png");
            Sprite[] playerWalk = LoadSprites(ArtP0 + "/Characters/chr_player_walk_up.png", "chr_player_walk_up");
            Sprite[] zombieWalk = LoadSprites(ArtP0 + "/Characters/zmb_normal_walk_up.png", "zmb_normal_walk_up");
            Sprite[] zombieAttack = LoadSprites(ArtP0 + "/Characters/zmb_normal_attack_up.png", "zmb_normal_attack_up");
            Sprite bulletSprite = LoadSingleSprite(ArtP0 + "/Projectiles/prj_bullet.png");
            Tile floorTile = AssetDatabase.LoadAssetAtPath<Tile>(ArtP0 + "/Environment/Tiles/FloorTile.asset");
            Tile wallTile = AssetDatabase.LoadAssetAtPath<Tile>(ArtP0 + "/Environment/Tiles/WallTile.asset");

            if (playerIdle == null || playerWalk.Length == 0 || zombieWalk.Length == 0 || zombieAttack.Length == 0
                || bulletSprite == null || floorTile == null || wallTile == null)
            {
                Debug.LogError("[Combat] P0 placeholder art missing under " + ArtP0 + "; abort scene build.");
                return;
            }

            ZombieView zombiePrefab = BuildZombiePrefab(zombieWalk, zombieAttack);
            BulletView bulletPrefab = BuildBulletPrefab(bulletSprite);
            EnemyProjectileView enemyProjectilePrefab = BuildEnemyProjectilePrefab(bulletSprite);

            Sprite dropDoubleDamageSprite = LoadOptionalSingleSprite(ArtP0 + "/Props/item_double_damage.png");
            Sprite dropInfiniteAmmoSprite = LoadOptionalSingleSprite(ArtP0 + "/Props/item_infinite_ammo.png");
            Sprite dropAmmoRefillSprite = LoadOptionalSingleSprite(ArtP0 + "/Props/item_ammo_refill.png");
            DropView dropPrefab = BuildDropPrefab(dropDoubleDamageSprite, dropInfiniteAmmoSprite, dropAmmoRefillSprite);

            var inputs = new BuildInputs
            {
                sessionConfig = sessionConfig,
                inputConfig = inputConfig,
                playerConfig = playerConfig,
                weaponConfig = weaponConfig,
                rifleConfig = rifleConfig,
                zombieConfigs = zombieConfigs,
                roundConfig = roundConfig,
                drinkConfigs = drinkConfigs,
                upgradeStationConfig = upgradeStationConfig,
                mysteryBoxConfig = mysteryBoxConfig,
                reviveConfig = reviveConfig,
                dropConfig = dropConfig,
                debugConfig = debugConfig,
                hudTextConfig = hudTextConfig,
                playerIdle = playerIdle,
                playerWalk = playerWalk,
                zombiePrefab = zombiePrefab,
                bulletPrefab = bulletPrefab,
                enemyProjectilePrefab = enemyProjectilePrefab,
                dropPrefab = dropPrefab,
                buyPointSprite = LoadOptionalSingleSprite(ArtP0 + "/Props/prop_weapon_buy.png"),
                doorClosed = LoadOptionalSingleSprite(ArtP0 + "/Props/door_a_b_closed.png"),
                doorOpen = LoadOptionalSingleSprite(ArtP0 + "/Props/door_a_b_open.png"),
                hatchClosed = LoadOptionalSingleSprite(ArtP0 + "/Props/spawn_hatch_closed.png"),
                hatchOpen = LoadOptionalSingleSprite(ArtP0 + "/Props/spawn_hatch_open.png"),
                plankSprite = LoadOptionalSingleSprite(ArtP0 + "/Props/spawn_board_plank.png"),
                drinkSprites = new[]
                {
                    LoadOptionalSingleSprite(ArtP0 + "/Props/" + DrinkMachineArtFiles[0]),
                    LoadOptionalSingleSprite(ArtP0 + "/Props/" + DrinkMachineArtFiles[1]),
                    LoadOptionalSingleSprite(ArtP0 + "/Props/" + DrinkMachineArtFiles[2]),
                    LoadOptionalSingleSprite(ArtP0 + "/Props/" + DrinkMachineArtFiles[3]),
                    LoadOptionalSingleSprite(ArtP0 + "/Props/" + DrinkMachineArtFiles[4])
                },
                upgradeSprite = LoadOptionalSingleSprite(ArtP0 + "/Props/fac_upgrade_machine.png"),
                mysteryClosed = LoadOptionalSingleSprite(ArtP0 + "/Props/fac_mystery_box_closed.png"),
                mysteryOpen = LoadOptionalSingleSprite(ArtP0 + "/Props/fac_mystery_box_open.png"),
                mysterySpin = File.Exists(ArtP0 + "/Props/fac_mystery_box_spin.png")
                    ? LoadSprites(ArtP0 + "/Props/fac_mystery_box_spin.png", "fac_mystery_box_spin")
                    : new Sprite[0],
                dropDoubleDamageSprite = dropDoubleDamageSprite,
                dropInfiniteAmmoSprite = dropInfiniteAmmoSprite,
                dropAmmoRefillSprite = dropAmmoRefillSprite,
                floorTile = floorTile,
                wallTile = wallTile
            };

            BuildScene(inputs);

            AddSceneToBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Combat] combat scene generated: " + ScenePath);
        }

        [MenuItem("ZombieDoomsday/Combat/Validate Configs")]
        public static void ValidateConfigs()
        {
            var guids = AssetDatabase.FindAssets("t:RuntimeConfigAsset");
            var assets = new List<RuntimeConfigAsset>();
            foreach (var guid in guids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<RuntimeConfigAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null)
                {
                    assets.Add(asset);
                }
            }

            try
            {
                var catalog = ConfigCatalog.Load(assets);
                Debug.Log("[Config] validation passed, " + catalog.Count + " config asset(s)");
            }
            catch (ConfigValidationException ex)
            {
                Debug.LogError("[Config] validation failed: " + ex.Message);
            }
        }

        // ---------------------------------------------------------------- configs

        private static SessionConfigAsset EnsureSessionConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<SessionConfigAsset>(SessionConfigPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ConfigsFolder);
            var asset = ScriptableObject.CreateInstance<SessionConfigAsset>();
            SetConfigId(asset, "session.core");
            AssetDatabase.CreateAsset(asset, SessionConfigPath);
            return asset;
        }

        private static InputConfigAsset EnsureInputConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<InputConfigAsset>(InputConfigPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ConfigsFolder);
            var asset = ScriptableObject.CreateInstance<InputConfigAsset>();
            SetConfigId(asset, "input.core");
            AssetDatabase.CreateAsset(asset, InputConfigPath);
            return asset;
        }

        private static HudTextConfigAsset EnsureHudTextConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<HudTextConfigAsset>(HudTextConfigPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ConfigsFolder);
            var asset = ScriptableObject.CreateInstance<HudTextConfigAsset>();
            SetConfigId(asset, "hud.text");
            AssetDatabase.CreateAsset(asset, HudTextConfigPath);
            return asset;
        }

        private static DebugConfigAsset EnsureDebugConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<DebugConfigAsset>(DebugConfigPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ConfigsFolder);
            var asset = ScriptableObject.CreateInstance<DebugConfigAsset>();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("configId").stringValue = "debug";
            serialized.FindProperty("startingGold").intValue = 0;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(asset, DebugConfigPath);
            return asset;
        }

        private static T EnsureAsset<T>(string path, string configId) where T : RuntimeConfigAsset
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ConfigsFolder);
            var asset = ScriptableObject.CreateInstance<T>();
            SetConfigId(asset, configId);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void SetConfigId(RuntimeConfigAsset asset, string configId)
        {
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("configId").stringValue = configId;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static MeleeZombieConfigAsset EnsureMeleeZombieConfig(
            string path, string configId, string displayName, float maxHealth, float moveSpeed, int killScore, int killGold,
            float attackDamage, float attackRange, float attackIntervalSeconds)
        {
            var existing = AssetDatabase.LoadAssetAtPath<MeleeZombieConfigAsset>(path);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ConfigsFolder);
            var asset = ScriptableObject.CreateInstance<MeleeZombieConfigAsset>();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("configId").stringValue = configId;
            serialized.FindProperty("displayName").stringValue = displayName;
            serialized.FindProperty("maxHealth").floatValue = maxHealth;
            serialized.FindProperty("moveSpeed").floatValue = moveSpeed;
            serialized.FindProperty("killScore").intValue = killScore;
            serialized.FindProperty("killGold").intValue = killGold;
            serialized.FindProperty("attackDamage").floatValue = attackDamage;
            serialized.FindProperty("attackRange").floatValue = attackRange;
            serialized.FindProperty("attackIntervalSeconds").floatValue = attackIntervalSeconds;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static RangedZombieConfigAsset EnsureRangedZombieConfig(
            string path, string configId, string displayName, float maxHealth, float moveSpeed, int killScore, int killGold,
            float attackDamage, float attackRange, float attackIntervalSeconds, float preferredRange, float projectileSpeed, float projectileLifetime)
        {
            var existing = AssetDatabase.LoadAssetAtPath<RangedZombieConfigAsset>(path);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ConfigsFolder);
            var asset = ScriptableObject.CreateInstance<RangedZombieConfigAsset>();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("configId").stringValue = configId;
            serialized.FindProperty("displayName").stringValue = displayName;
            serialized.FindProperty("maxHealth").floatValue = maxHealth;
            serialized.FindProperty("moveSpeed").floatValue = moveSpeed;
            serialized.FindProperty("killScore").intValue = killScore;
            serialized.FindProperty("killGold").intValue = killGold;
            serialized.FindProperty("attackDamage").floatValue = attackDamage;
            serialized.FindProperty("attackRange").floatValue = attackRange;
            serialized.FindProperty("attackIntervalSeconds").floatValue = attackIntervalSeconds;
            serialized.FindProperty("preferredRange").floatValue = preferredRange;
            serialized.FindProperty("projectileSpeed").floatValue = projectileSpeed;
            serialized.FindProperty("projectileLifetime").floatValue = projectileLifetime;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static RoundConfigAsset EnsureRoundConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<RoundConfigAsset>(RoundConfigPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ConfigsFolder);
            var asset = ScriptableObject.CreateInstance<RoundConfigAsset>();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("configId").stringValue = "rounds.default";
            serialized.FindProperty("intermissionSeconds").floatValue = 3f;

            int[] counts = { 6, 8, 10, 12, 14 };
            float[] intervals = { 1.0f, 0.9f, 0.8f, 0.7f, 0.6f };
            int[] maxAlives = { 4, 5, 6, 7, 8 };
            float[] healthMults = { 1.0f, 1.15f, 1.3f, 1.5f, 1.75f };
            float[] speedMults = { 1.0f, 1.0f, 1.05f, 1.1f, 1.15f };

            var roundsProp = serialized.FindProperty("rounds");
            roundsProp.arraySize = counts.Length;
            for (int i = 0; i < counts.Length; i++)
            {
                var element = roundsProp.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("zombieCount").intValue = counts[i];
                element.FindPropertyRelative("spawnInterval").floatValue = intervals[i];
                element.FindPropertyRelative("maxAlive").intValue = maxAlives[i];
                element.FindPropertyRelative("healthMultiplier").floatValue = healthMults[i];
                element.FindPropertyRelative("speedMultiplier").floatValue = speedMults[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(asset, RoundConfigPath);
            return asset;
        }

        private static WeaponConfigAsset EnsureRifleConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<WeaponConfigAsset>(RifleConfigPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ConfigsFolder);
            var asset = ScriptableObject.CreateInstance<WeaponConfigAsset>();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("configId").stringValue = "weapon.rifle";
            serialized.FindProperty("displayName").stringValue = "步枪";
            serialized.FindProperty("damage").floatValue = 25f;
            serialized.FindProperty("fireInterval").floatValue = 0.12f;
            serialized.FindProperty("reloadSeconds").floatValue = 1.6f;
            serialized.FindProperty("magazineSize").intValue = 24;
            serialized.FindProperty("reserveAmmo").intValue = 120;
            serialized.FindProperty("bulletSpeed").floatValue = 24f;
            serialized.FindProperty("bulletLifetimeSeconds").floatValue = 1.2f;
            serialized.FindProperty("muzzleOffset").floatValue = 0.6f;
            serialized.FindProperty("purchasePrice").intValue = 500;
            serialized.FindProperty("refillPrice").intValue = 100;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(asset, RifleConfigPath);
            return asset;
        }

        private static DrinkConfigAsset EnsureDrinkConfig(string path, string configId, string displayName, DrinkKind kind, int price, StatId stat, ModifierOp op, float value)
        {
            var existing = AssetDatabase.LoadAssetAtPath<DrinkConfigAsset>(path);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ConfigsFolder);
            var asset = ScriptableObject.CreateInstance<DrinkConfigAsset>();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("configId").stringValue = configId;
            serialized.FindProperty("displayName").stringValue = displayName;
            serialized.FindProperty("kind").enumValueIndex = (int)kind;
            serialized.FindProperty("price").intValue = price;
            serialized.FindProperty("maxPurchases").intValue = 3;
            serialized.FindProperty("stat").enumValueIndex = (int)stat;
            serialized.FindProperty("op").enumValueIndex = (int)op;
            serialized.FindProperty("value").floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static UpgradeStationConfigAsset EnsureUpgradeStationConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<UpgradeStationConfigAsset>(UpgradeStationConfigPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ConfigsFolder);
            var asset = ScriptableObject.CreateInstance<UpgradeStationConfigAsset>();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("configId").stringValue = "upgrade.station";
            serialized.FindProperty("label").stringValue = "Upgrade Station";
            serialized.FindProperty("price").intValue = 400;
            serialized.FindProperty("stat").enumValueIndex = (int)StatId.WeaponDamage;
            serialized.FindProperty("op").enumValueIndex = (int)ModifierOp.Multiply;
            serialized.FindProperty("value").floatValue = 1.35f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(asset, UpgradeStationConfigPath);
            return asset;
        }

        private static MysteryBoxConfigAsset EnsureMysteryBoxConfig(WeaponConfigAsset pistol, WeaponConfigAsset rifle)
        {
            var existing = AssetDatabase.LoadAssetAtPath<MysteryBoxConfigAsset>(MysteryBoxConfigPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ConfigsFolder);
            var asset = ScriptableObject.CreateInstance<MysteryBoxConfigAsset>();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("configId").stringValue = "mystery.box";
            serialized.FindProperty("label").stringValue = "Mystery Box";
            serialized.FindProperty("price").intValue = 600;
            serialized.FindProperty("spinSeconds").floatValue = 2.5f;
            serialized.FindProperty("ownedWeightFactor").floatValue = 0.35f;
            serialized.FindProperty("repeatStat").enumValueIndex = (int)StatId.WeaponDamage;
            serialized.FindProperty("repeatOp").enumValueIndex = (int)ModifierOp.Multiply;
            serialized.FindProperty("repeatValue").floatValue = 1.15f;
            var pool = serialized.FindProperty("weaponPool");
            pool.arraySize = 2;
            pool.GetArrayElementAtIndex(0).objectReferenceValue = pistol;
            pool.GetArrayElementAtIndex(1).objectReferenceValue = rifle;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(asset, MysteryBoxConfigPath);
            return asset;
        }

        private static ReviveConfigAsset EnsureReviveConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<ReviveConfigAsset>(ReviveConfigPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ConfigsFolder);
            var asset = ScriptableObject.CreateInstance<ReviveConfigAsset>();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("configId").stringValue = "revive.rules";
            serialized.FindProperty("invulnerabilitySeconds").floatValue = 1.5f;
            var grants = serialized.FindProperty("grants");
            grants.arraySize = 2;
            var first = grants.GetArrayElementAtIndex(0);
            first.FindPropertyRelative("round").intValue = 3;
            first.FindPropertyRelative("count").intValue = 1;
            var second = grants.GetArrayElementAtIndex(1);
            second.FindPropertyRelative("round").intValue = 6;
            second.FindPropertyRelative("count").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(asset, ReviveConfigPath);
            return asset;
        }

        private static DropConfigAsset EnsureDropConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<DropConfigAsset>(DropConfigPath);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ConfigsFolder);
            var asset = ScriptableObject.CreateInstance<DropConfigAsset>();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("configId").stringValue = "drop.table";
            serialized.FindProperty("dropChancePercent").floatValue = 4f;
            serialized.FindProperty("doubleDamageWeight").floatValue = 1f;
            serialized.FindProperty("infiniteAmmoWeight").floatValue = 1f;
            serialized.FindProperty("ammoRefillWeight").floatValue = 1f;
            serialized.FindProperty("doubleDamageSeconds").floatValue = 15f;
            serialized.FindProperty("doubleDamageMultiplier").floatValue = 2f;
            serialized.FindProperty("infiniteAmmoSeconds").floatValue = 15f;
            serialized.FindProperty("dropLifetimeSeconds").floatValue = 25f;
            serialized.FindProperty("pickupRadius").floatValue = 0.9f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(asset, DropConfigPath);
            return asset;
        }

        // ---------------------------------------------------------------- map tiles & objects

        /// <summary>
        /// Paints the fixed seed rooms/walls and the door/hatch gaps as Floor/Walls tilemaps
        /// with a composite wall collider. At runtime the navigation grid is sampled from
        /// the Floor tiles; nothing is carved at runtime.
        /// </summary>
        private static void BuildMapTiles(Tile floorTile, Tile wallTile)
        {
            var gridGo = new GameObject("Grid");
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            var floorGo = new GameObject("Floor");
            floorGo.transform.SetParent(gridGo.transform, false);
            var floorMap = floorGo.AddComponent<Tilemap>();
            var floorRenderer = floorGo.AddComponent<TilemapRenderer>();
            floorRenderer.sortingOrder = -10;

            var wallsGo = new GameObject("Walls");
            wallsGo.transform.SetParent(gridGo.transform, false);
            var wallsMap = wallsGo.AddComponent<Tilemap>();
            var wallsRenderer = wallsGo.AddComponent<TilemapRenderer>();
            wallsRenderer.sortingOrder = -5;
            var wallsCollider = wallsGo.AddComponent<TilemapCollider2D>();
            var wallsBody = wallsGo.AddComponent<Rigidbody2D>();
            wallsBody.bodyType = RigidbodyType2D.Static;
            var composite = wallsGo.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
            wallsCollider.usedByComposite = true;

            Vector2Int[] doorCells = SeedDoorCells;
            Vector2Int[] hatchExits = SeedHatchExitCells;
            for (int x = GridOriginX; x < GridOriginX + GridWidth; x++)
            {
                for (int y = GridOriginY; y < GridOriginY + GridHeight; y++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    if (MapLayout.IsWallCell(x, y, doorCells, hatchExits))
                    {
                        wallsMap.SetTile(cell, wallTile);
                    }
                    else if (MapLayout.IsFloorCell(x, y, doorCells, hatchExits))
                    {
                        floorMap.SetTile(cell, floorTile);
                    }
                }
            }

            wallsMap.RefreshAllTiles();
            wallsCollider.ProcessTilemapChanges();
            composite.GenerateGeometry();
            if (composite.pathCount > 0)
            {
                Debug.Log("[Combat] wall composite geometry generated: " + composite.pathCount + " path(s)");
            }
            else
            {
                Debug.LogWarning("[Combat] wall composite geometry is empty; walls would not block movement");
            }
        }

        /// <summary>
        /// Creates a standalone door scene object: SpriteRenderer + BoxCollider2D (the blocking
        /// volume that disappears while the door is open) + configured DoorView. The collider
        /// bounds (grid-aligned) define which cells the door blocks and later opens.
        /// </summary>
        internal static DoorView CreateDoorObject(
            string id,
            string label,
            int openRound,
            Vector2 center,
            Vector2 size,
            Sprite closedSprite,
            Sprite openSprite)
        {
            var doorGo = new GameObject("Door_" + id);
            doorGo.transform.position = new Vector3(center.x, center.y, 0f);

            var renderer = doorGo.AddComponent<SpriteRenderer>();
            renderer.sprite = closedSprite;
            renderer.sortingOrder = 5;

            var collider = doorGo.AddComponent<BoxCollider2D>();
            collider.size = size;

            var view = doorGo.AddComponent<DoorView>();
            view.Configure(id, label, openRound, renderer, collider, closedSprite, openSprite);
            return view;
        }

        /// <summary>
        /// Creates a standalone spawn hatch scene object placed at the centre of its exit
        /// cell: sprite, blocker collider, one plank renderer per board and a configured
        /// SpawnHatchView (linked door object decides when it unlocks).
        /// </summary>
        internal static SpawnHatchView CreateHatchObject(
            string id,
            DoorView linkedDoor,
            int maxBoards,
            float tearSeconds,
            float repairSeconds,
            int repairScore,
            float interactionRadius,
            Vector2Int exitWorldCell,
            Sprite closedSprite,
            Sprite openSprite,
            Sprite plankSprite)
        {
            Vector2 center = MapLayout.HatchCellCenter(exitWorldCell);
            var hatchGo = new GameObject("SpawnHatch_" + id);
            hatchGo.transform.position = new Vector3(center.x, center.y, 0f);

            var renderer = hatchGo.AddComponent<SpriteRenderer>();
            renderer.sprite = closedSprite;
            renderer.sortingOrder = 3;

            var blockerGo = new GameObject("BoardBlocker");
            blockerGo.transform.SetParent(hatchGo.transform, false);
            var blockerCollider = blockerGo.AddComponent<BoxCollider2D>();
            blockerCollider.size = new Vector2(1f, 1f);

            int plankCount = maxBoards > 0 ? maxBoards : 0;
            var plankRenderers = new SpriteRenderer[plankCount];
            for (int p = 0; p < plankCount; p++)
            {
                var plankGo = new GameObject("Plank_" + p);
                plankGo.transform.SetParent(hatchGo.transform, false);
                float y = -(plankCount - 1) * 0.08f + p * 0.16f;
                plankGo.transform.localPosition = new Vector3(0f, y, 0f);
                plankGo.transform.localScale = new Vector3(0.78f, 0.16f, 1f);
                var plankRenderer = plankGo.AddComponent<SpriteRenderer>();
                plankRenderer.sprite = plankSprite;
                plankRenderer.sortingOrder = 6;
                plankRenderers[p] = plankRenderer;
            }

            var view = hatchGo.AddComponent<SpawnHatchView>();

            // Child marker that tells the runtime where zombies appear (and which side they
            // approach from). Move this object in the scene to choose the spawn spot.
            Vector2Int outward = ResolveHatchOutwardForEditing(exitWorldCell);
            Vector2 spawnCenter = MapLayout.DefaultHatchSpawn(exitWorldCell, outward);
            var spawnPointGo = new GameObject("SpawnPoint");
            spawnPointGo.transform.SetParent(hatchGo.transform, false);
            spawnPointGo.transform.position = new Vector3(spawnCenter.x, spawnCenter.y, 0f);

            view.Configure(
                id, linkedDoor, maxBoards, tearSeconds, repairSeconds, repairScore,
                renderer, plankRenderers, blockerCollider, closedSprite, openSprite, interactionRadius, spawnPointGo.transform);
            return view;
        }

        /// <summary>
        /// Outward direction for a hatch exit cell while editing: prefers fixed-room
        /// geometry, then adjacent painted floor tiles in the active scene, then west.
        /// </summary>
        internal static Vector2Int ResolveHatchOutwardForEditing(Vector2Int exitWorldCell)
        {
            MapSceneTiles tiles = MapSceneTiles.Capture();
            if (tiles != null && tiles.Valid)
            {
                return tiles.ResolveHatchOutward(exitWorldCell);
            }

            Vector2Int outward;
            if (MapLayout.TryGetHatchOutward(exitWorldCell, out outward))
            {
                return outward;
            }

            return Vector2Int.left;
        }

        /// <summary>Seed map objects: one A→B door and four hatches (b hatches linked to the door).</summary>
        private static void BuildDefaultMapObjects(Sprite doorClosed, Sprite doorOpen, Sprite hatchClosed, Sprite hatchOpen, Sprite plankSprite)
        {
            DoorView door = CreateDoorObject(
                SeedDoorId, SeedDoorLabel, SeedDoorOpenRound, SeedDoorCenter, SeedDoorSize, doorClosed, doorOpen);

            for (int i = 0; i < SeedHatchIds.Length; i++)
            {
                DoorView linkedDoor = string.IsNullOrEmpty(SeedHatchLinkedDoorIds[i]) ? null : door;
                CreateHatchObject(
                    SeedHatchIds[i],
                    linkedDoor,
                    6,
                    2.5f,
                    1.5f,
                    10,
                    1.7f,
                    SeedHatchExitCells[i],
                    hatchClosed,
                    hatchOpen,
                    plankSprite);
            }
        }

        // ---------------------------------------------------------------- prefabs

        private static ZombieView BuildZombiePrefab(Sprite[] walkSprites, Sprite[] attackSprites)
        {
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(PrefabFolder);

            var go = new GameObject("Zombie");

            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.32f;

            // Sprite lives on a child "Visual" so facing rotation never touches the
            // interpolated Rigidbody2D root (same pattern as the player).
            var visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(go.transform, false);
            var renderer = visualGo.AddComponent<SpriteRenderer>();
            renderer.sprite = walkSprites[0];
            renderer.sortingOrder = 9;

            var view = go.AddComponent<ZombieView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("body").objectReferenceValue = body;
            serialized.FindProperty("spriteRenderer").objectReferenceValue = renderer;
            serialized.FindProperty("visualRoot").objectReferenceValue = visualGo.transform;
            SetSpriteArray(serialized.FindProperty("walkSprites"), walkSprites);
            SetSpriteArray(serialized.FindProperty("attackSprites"), attackSprites);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + "/Zombie.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<ZombieView>();
        }

        private static BulletView BuildBulletPrefab(Sprite bulletSprite)
        {
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(PrefabFolder);

            var go = new GameObject("Bullet");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = bulletSprite;
            renderer.sortingOrder = 20;

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;

            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.12f;
            collider.isTrigger = true;

            var view = go.AddComponent<BulletView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("body").objectReferenceValue = body;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + "/Bullet.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<BulletView>();
        }

        private static EnemyProjectileView BuildEnemyProjectilePrefab(Sprite bulletSprite)
        {
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(PrefabFolder);

            var go = new GameObject("EnemyProjectile");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = bulletSprite;
            renderer.color = new Color(1f, 0.5f, 0.25f, 1f);
            renderer.sortingOrder = 18;

            var view = go.AddComponent<EnemyProjectileView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("spriteRenderer").objectReferenceValue = renderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + "/EnemyProjectile.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<EnemyProjectileView>();
        }

        private static DropView BuildDropPrefab(Sprite doubleDamage, Sprite infiniteAmmo, Sprite ammoRefill)
        {
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(PrefabFolder);

            var go = new GameObject("Drop");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 7;

            var view = go.AddComponent<DropView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("spriteRenderer").objectReferenceValue = renderer;
            serialized.FindProperty("doubleDamageSprite").objectReferenceValue = doubleDamage;
            serialized.FindProperty("infiniteAmmoSprite").objectReferenceValue = infiniteAmmo;
            serialized.FindProperty("ammoRefillSprite").objectReferenceValue = ammoRefill;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + "/Drop.prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return prefab.GetComponent<DropView>();
        }

        private static void SetSpriteArray(SerializedProperty property, Sprite[] sprites)
        {
            property.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }

        // ---------------------------------------------------------------- scene

        private static void BuildScene(BuildInputs inputs)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<StandaloneInputModule>();

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 9f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.12f, 1f);
            cameraGo.AddComponent<CameraFollow2D>();

            // Base map tiles + standalone door / spawn hatch scene objects.
            BuildMapTiles(inputs.floorTile, inputs.wallTile);
            BuildDefaultMapObjects(inputs.doorClosed, inputs.doorOpen, inputs.hatchClosed, inputs.hatchOpen, inputs.plankSprite);

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Debug HUD (phase / time / hints).
            var debugHudGo = new GameObject("DebugHud");
            var debugCanvas = debugHudGo.AddComponent<Canvas>();
            debugCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var debugScaler = debugHudGo.AddComponent<CanvasScaler>();
            debugScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            debugScaler.referenceResolution = new Vector2(1920f, 1080f);
            debugHudGo.AddComponent<GraphicRaycaster>();
            var debugHud = debugHudGo.AddComponent<DebugHudView>();
            var debugSerialized = new SerializedObject(debugHud);
            debugSerialized.FindProperty("phaseText").objectReferenceValue = CreateText(debugHudGo.transform, font, "PhaseText", new Vector2(20f, -20f), 30, TextAnchor.UpperLeft);
            debugSerialized.FindProperty("timeText").objectReferenceValue = CreateText(debugHudGo.transform, font, "TimeText", new Vector2(20f, -60f), 30, TextAnchor.UpperLeft);
            debugSerialized.FindProperty("hintText").objectReferenceValue = CreateText(debugHudGo.transform, font, "HintText", new Vector2(20f, -100f), 24, TextAnchor.UpperLeft);
            debugSerialized.FindProperty("textConfig").objectReferenceValue = inputs.hudTextConfig;
            debugSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Combat HUD (round / health / weapon / score / gold / prompt / hint).
            var combatHudGo = new GameObject("CombatHud");
            var combatCanvas = combatHudGo.AddComponent<Canvas>();
            combatCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var combatScaler = combatHudGo.AddComponent<CanvasScaler>();
            combatScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            combatScaler.referenceResolution = new Vector2(1920f, 1080f);
            combatHudGo.AddComponent<GraphicRaycaster>();
            var combatHud = combatHudGo.AddComponent<CombatHudView>();
            var combatSerialized = new SerializedObject(combatHud);
            var roundText = CreateRightText(combatHudGo.transform, font, "RoundText", new Vector2(-20f, -20f), 30);
            var healthText = CreateRightText(combatHudGo.transform, font, "HealthText", new Vector2(-20f, -60f), 30);
            var weaponText = CreateRightText(combatHudGo.transform, font, "WeaponText", new Vector2(-20f, -100f), 30);
            var scoreText = CreateRightText(combatHudGo.transform, font, "ScoreText", new Vector2(-20f, -140f), 30);
            var goldText = CreateRightText(combatHudGo.transform, font, "GoldText", new Vector2(-20f, -180f), 30);
            var reviveText = CreateRightText(combatHudGo.transform, font, "ReviveText", new Vector2(-20f, -220f), 30);
            var buffText = CreateRightText(combatHudGo.transform, font, "BuffText", new Vector2(-20f, -260f), 30);

            var hintTextGo = new GameObject("HintText");
            hintTextGo.transform.SetParent(combatHudGo.transform, false);
            var hintText = hintTextGo.AddComponent<Text>();
            hintText.font = font;
            hintText.fontSize = 28;
            hintText.color = Color.white;
            hintText.alignment = TextAnchor.MiddleCenter;
            var hintRect = hintText.rectTransform;
            hintRect.anchorMin = new Vector2(0.5f, 0f);
            hintRect.anchorMax = new Vector2(0.5f, 0f);
            hintRect.pivot = new Vector2(0.5f, 0f);
            hintRect.anchoredPosition = new Vector2(0f, 30f);
            hintRect.sizeDelta = new Vector2(600f, 40f);

            var promptTextGo = new GameObject("PromptText");
            promptTextGo.transform.SetParent(combatHudGo.transform, false);
            var promptText = promptTextGo.AddComponent<Text>();
            promptText.font = font;
            promptText.fontSize = 26;
            promptText.color = new Color(1f, 0.9f, 0.55f, 1f);
            promptText.alignment = TextAnchor.MiddleCenter;
            var promptRect = promptText.rectTransform;
            promptRect.anchorMin = new Vector2(0.5f, 0f);
            promptRect.anchorMax = new Vector2(0.5f, 0f);
            promptRect.pivot = new Vector2(0.5f, 0f);
            promptRect.anchoredPosition = new Vector2(0f, 72f);
            promptRect.sizeDelta = new Vector2(700f, 36f);

            var toastTextGo = new GameObject("ToastText");
            toastTextGo.transform.SetParent(combatHudGo.transform, false);
            var toastText = toastTextGo.AddComponent<Text>();
            toastText.font = font;
            toastText.fontSize = 28;
            toastText.color = new Color(1f, 0.92f, 0.6f, 1f);
            toastText.alignment = TextAnchor.MiddleCenter;
            var toastRect = toastText.rectTransform;
            toastRect.anchorMin = new Vector2(0.5f, 1f);
            toastRect.anchorMax = new Vector2(0.5f, 1f);
            toastRect.pivot = new Vector2(0.5f, 1f);
            toastRect.anchoredPosition = new Vector2(0f, -160f);
            toastRect.sizeDelta = new Vector2(800f, 40f);

            // Top-of-screen Tab prompt shown during intermission.
            var nextRoundPromptGo = new GameObject("NextRoundPrompt");
            nextRoundPromptGo.transform.SetParent(combatHudGo.transform, false);
            var nextRoundPromptText = nextRoundPromptGo.AddComponent<Text>();
            nextRoundPromptText.font = font;
            nextRoundPromptText.fontSize = 34;
            nextRoundPromptText.color = new Color(1f, 0.92f, 0.55f, 1f);
            nextRoundPromptText.alignment = TextAnchor.MiddleCenter;
            nextRoundPromptText.raycastTarget = false;
            nextRoundPromptText.text = inputs.hudTextConfig.NextRoundPrompt;
            var nextRoundPromptRect = nextRoundPromptText.rectTransform;
            nextRoundPromptRect.anchorMin = new Vector2(0.5f, 1f);
            nextRoundPromptRect.anchorMax = new Vector2(0.5f, 1f);
            nextRoundPromptRect.pivot = new Vector2(0.5f, 1f);
            nextRoundPromptRect.anchoredPosition = new Vector2(0f, -18f);
            nextRoundPromptRect.sizeDelta = new Vector2(1000f, 52f);
            var nextRoundPromptOutline = nextRoundPromptGo.AddComponent<Outline>();
            nextRoundPromptOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            nextRoundPromptOutline.effectDistance = new Vector2(2f, -2f);

            combatSerialized.FindProperty("roundText").objectReferenceValue = roundText;
            combatSerialized.FindProperty("healthText").objectReferenceValue = healthText;
            combatSerialized.FindProperty("weaponText").objectReferenceValue = weaponText;
            combatSerialized.FindProperty("scoreText").objectReferenceValue = scoreText;
            combatSerialized.FindProperty("goldText").objectReferenceValue = goldText;
            combatSerialized.FindProperty("reviveText").objectReferenceValue = reviveText;
            combatSerialized.FindProperty("buffText").objectReferenceValue = buffText;
            combatSerialized.FindProperty("promptText").objectReferenceValue = promptText;
            combatSerialized.FindProperty("hintText").objectReferenceValue = hintText;
            combatSerialized.FindProperty("toastText").objectReferenceValue = toastText;
            combatSerialized.FindProperty("nextRoundPromptText").objectReferenceValue = nextRoundPromptText;
            combatSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Map tiles, doors and spawn hatches are ordinary scene objects created above;
            // MapObjectSystem discovers them at startup (no config coordinates involved).

            // Player at world origin (area A). The sprite lives on a child "Visual" so script
            // aim rotation never touches the interpolated Rigidbody2D transform.
            var playerGo = new GameObject("Player");

            var playerBody = playerGo.AddComponent<Rigidbody2D>();
            playerBody.gravityScale = 0f;
            playerBody.freezeRotation = true;
            playerBody.interpolation = RigidbodyInterpolation2D.Interpolate;
            playerBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var playerCollider = playerGo.AddComponent<CircleCollider2D>();
            playerCollider.radius = 0.35f;

            var playerVisualGo = new GameObject("Visual");
            playerVisualGo.transform.SetParent(playerGo.transform, false);
            var playerRenderer = playerVisualGo.AddComponent<SpriteRenderer>();
            playerRenderer.sprite = inputs.playerIdle;
            playerRenderer.sortingOrder = 10;

            var playerView = playerGo.AddComponent<PlayerView>();
            var playerSerialized = new SerializedObject(playerView);
            playerSerialized.FindProperty("body").objectReferenceValue = playerBody;
            playerSerialized.FindProperty("spriteRenderer").objectReferenceValue = playerRenderer;
            playerSerialized.FindProperty("visualRoot").objectReferenceValue = playerVisualGo.transform;
            playerSerialized.FindProperty("idleSprite").objectReferenceValue = inputs.playerIdle;
            SetSpriteArray(playerSerialized.FindProperty("walkSprites"), inputs.playerWalk);
            playerSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Weapon purchase point moved into area B (unlocked by opening the door).
            var buyPointGo = new GameObject("WeaponBuyPoint");
            buyPointGo.transform.position = new Vector3(22.5f, 4.5f, 0f);
            var buyPointRenderer = buyPointGo.AddComponent<SpriteRenderer>();
            buyPointRenderer.sprite = inputs.buyPointSprite;
            buyPointRenderer.sortingOrder = 8;
            var buyPointView = buyPointGo.AddComponent<WeaponPurchasePointView>();
            var buyPointSerialized = new SerializedObject(buyPointView);
            buyPointSerialized.FindProperty("spriteRenderer").objectReferenceValue = buyPointRenderer;
            buyPointSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Growth facilities in area A: five drink machines on the top row, one upgrade
            // station and one mystery box on the bottom row (no colliders on any of them).
            var drinkViews = new DrinkMachineView[DrinkIds.Length];
            for (int d = 0; d < DrinkIds.Length; d++)
            {
                var machineGo = new GameObject(DrinkMachineNames[d]);
                machineGo.transform.position = new Vector3(DrinkMachinePositions[d].x, DrinkMachinePositions[d].y, 0f);
                var machineRenderer = machineGo.AddComponent<SpriteRenderer>();
                machineRenderer.sprite = inputs.drinkSprites != null && d < inputs.drinkSprites.Length ? inputs.drinkSprites[d] : null;
                machineRenderer.sortingOrder = 8;
                var machineView = machineGo.AddComponent<DrinkMachineView>();
                var machineSerialized = new SerializedObject(machineView);
                machineSerialized.FindProperty("drinkId").stringValue = DrinkIds[d];
                machineSerialized.FindProperty("spriteRenderer").objectReferenceValue = machineRenderer;
                machineSerialized.FindProperty("placeholderColor").colorValue = DrinkMachineColors[d];
                machineSerialized.ApplyModifiedPropertiesWithoutUndo();
                drinkViews[d] = machineView;
            }

            var upgradeStationGo = new GameObject("UpgradeStation");
            upgradeStationGo.transform.position = new Vector3(UpgradeStationPosition.x, UpgradeStationPosition.y, 0f);
            var upgradeRenderer = upgradeStationGo.AddComponent<SpriteRenderer>();
            upgradeRenderer.sprite = inputs.upgradeSprite;
            upgradeRenderer.sortingOrder = 8;
            var upgradeStationView = upgradeStationGo.AddComponent<UpgradeStationView>();
            var upgradeSerialized = new SerializedObject(upgradeStationView);
            upgradeSerialized.FindProperty("spriteRenderer").objectReferenceValue = upgradeRenderer;
            upgradeSerialized.ApplyModifiedPropertiesWithoutUndo();

            var mysteryBoxGo = new GameObject("MysteryBox");
            mysteryBoxGo.transform.position = new Vector3(MysteryBoxPosition.x, MysteryBoxPosition.y, 0f);
            var mysteryRenderer = mysteryBoxGo.AddComponent<SpriteRenderer>();
            mysteryRenderer.sprite = inputs.mysteryClosed;
            mysteryRenderer.sortingOrder = 8;
            var mysteryBoxView = mysteryBoxGo.AddComponent<MysteryBoxView>();
            var mysterySerialized = new SerializedObject(mysteryBoxView);
            mysterySerialized.FindProperty("spriteRenderer").objectReferenceValue = mysteryRenderer;
            mysterySerialized.FindProperty("closedSprite").objectReferenceValue = inputs.mysteryClosed;
            mysterySerialized.FindProperty("openSprite").objectReferenceValue = inputs.mysteryOpen;
            SetSpriteArray(mysterySerialized.FindProperty("spinSprites"), inputs.mysterySpin ?? new Sprite[0]);
            mysterySerialized.ApplyModifiedPropertiesWithoutUndo();

            // Interaction controller: facility interactables; doors and hatches are registered at
            // runtime by CombatDirector from the generated map.
            var interactionGo = new GameObject("Interaction");
            var interactionController = interactionGo.AddComponent<InteractionController>();
            var interactionSerialized = new SerializedObject(interactionController);
            var interactableComponents = new List<Component>();
            interactableComponents.Add(buyPointView);
            interactableComponents.AddRange(drinkViews);
            interactableComponents.Add(upgradeStationView);
            interactableComponents.Add(mysteryBoxView);
            var interactablesProp = interactionSerialized.FindProperty("interactables");
            interactablesProp.arraySize = interactableComponents.Count;
            for (int i = 0; i < interactableComponents.Count; i++)
            {
                interactablesProp.GetArrayElementAtIndex(i).objectReferenceValue = interactableComponents[i];
            }

            interactionSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Combat director.
            var combatGo = new GameObject("Combat");
            var director = combatGo.AddComponent<CombatDirector>();
            var directorSerialized = new SerializedObject(director);
            directorSerialized.FindProperty("playerConfig").objectReferenceValue = inputs.playerConfig;
            var zombieConfigsProp = directorSerialized.FindProperty("zombieConfigs");
            zombieConfigsProp.arraySize = inputs.zombieConfigs.Length;
            for (int z = 0; z < inputs.zombieConfigs.Length; z++)
            {
                zombieConfigsProp.GetArrayElementAtIndex(z).objectReferenceValue = inputs.zombieConfigs[z];
            }

            directorSerialized.FindProperty("roundConfig").objectReferenceValue = inputs.roundConfig;
            directorSerialized.FindProperty("buyPointWeaponConfig").objectReferenceValue = inputs.rifleConfig;
            var weaponsProp = directorSerialized.FindProperty("initialWeapons");
            weaponsProp.arraySize = 1;
            weaponsProp.GetArrayElementAtIndex(0).objectReferenceValue = inputs.weaponConfig;
            directorSerialized.FindProperty("playerView").objectReferenceValue = playerView;
            directorSerialized.FindProperty("zombiePrefab").objectReferenceValue = inputs.zombiePrefab;
            directorSerialized.FindProperty("bulletPrefab").objectReferenceValue = inputs.bulletPrefab;
            directorSerialized.FindProperty("enemyProjectilePrefab").objectReferenceValue = inputs.enemyProjectilePrefab;
            directorSerialized.FindProperty("hud").objectReferenceValue = combatHud;
            directorSerialized.FindProperty("purchasePointView").objectReferenceValue = buyPointView;
            directorSerialized.FindProperty("interactionController").objectReferenceValue = interactionController;

            var drinksProp = directorSerialized.FindProperty("drinkConfigs");
            drinksProp.arraySize = inputs.drinkConfigs.Length;
            for (int d = 0; d < inputs.drinkConfigs.Length; d++)
            {
                drinksProp.GetArrayElementAtIndex(d).objectReferenceValue = inputs.drinkConfigs[d];
            }

            directorSerialized.FindProperty("upgradeStationConfig").objectReferenceValue = inputs.upgradeStationConfig;
            directorSerialized.FindProperty("mysteryBoxConfig").objectReferenceValue = inputs.mysteryBoxConfig;
            directorSerialized.FindProperty("reviveConfig").objectReferenceValue = inputs.reviveConfig;
            directorSerialized.FindProperty("dropConfig").objectReferenceValue = inputs.dropConfig;
            directorSerialized.FindProperty("debugConfig").objectReferenceValue = inputs.debugConfig;
            directorSerialized.FindProperty("hudTextConfig").objectReferenceValue = inputs.hudTextConfig;
            var drinkViewsProp = directorSerialized.FindProperty("drinkMachineViews");
            drinkViewsProp.arraySize = drinkViews.Length;
            for (int d = 0; d < drinkViews.Length; d++)
            {
                drinkViewsProp.GetArrayElementAtIndex(d).objectReferenceValue = drinkViews[d];
            }

            var upgradeViewsProp = directorSerialized.FindProperty("upgradeStationViews");
            upgradeViewsProp.arraySize = 1;
            upgradeViewsProp.GetArrayElementAtIndex(0).objectReferenceValue = upgradeStationView;
            var mysteryViewsProp = directorSerialized.FindProperty("mysteryBoxViews");
            mysteryViewsProp.arraySize = 1;
            mysteryViewsProp.GetArrayElementAtIndex(0).objectReferenceValue = mysteryBoxView;
            directorSerialized.FindProperty("dropPrefab").objectReferenceValue = inputs.dropPrefab;

            directorSerialized.ApplyModifiedPropertiesWithoutUndo();

            combatSerialized.FindProperty("director").objectReferenceValue = director;
            combatSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Composition root.
            var bootGo = new GameObject("Boot");
            var root = bootGo.AddComponent<CompositionRoot>();
            var rootSerialized = new SerializedObject(root);
            rootSerialized.FindProperty("sessionConfig").objectReferenceValue = inputs.sessionConfig;
            rootSerialized.FindProperty("inputConfig").objectReferenceValue = inputs.inputConfig;
            rootSerialized.FindProperty("mainCamera").objectReferenceValue = camera;
            rootSerialized.FindProperty("debugHud").objectReferenceValue = debugHud;
            rootSerialized.ApplyModifiedPropertiesWithoutUndo();

            var sessionMenu = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/SessionMenu.prefab");
            PrefabUtility.InstantiatePrefab(sessionMenu, scene);

            EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void SetComponentArray(SerializedProperty property, Component[] components)
        {
            property.arraySize = components.Length;
            for (int i = 0; i < components.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = components[i];
            }
        }

        private static Text CreateText(Transform parent, Font font, string objectName, Vector2 anchoredPosition, int fontSize, TextAnchor alignment)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = alignment;
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(900f, fontSize + 8f);
            return text;
        }

        private static Text CreateRightText(Transform parent, Font font, string objectName, Vector2 anchoredPosition, int fontSize)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.UpperRight;
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(700f, fontSize + 8f);
            return text;
        }

        private static void AddSceneToBuildSettings()
        {
            var existing = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var scene = existing.Find(s => s.path == ScenePath);
            if (scene == null) existing.Add(new EditorBuildSettingsScene(ScenePath, true));
            else scene.enabled = true;
            EditorBuildSettings.scenes = existing.ToArray();
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        // ---------------------------------------------------------------- art

        private static Sprite LoadSingleSprite(string path)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (var asset in assets)
            {
                if (asset is Sprite sprite)
                {
                    return sprite;
                }
            }

            return null;
        }

        private static Sprite LoadOptionalSingleSprite(string path)
        {
            return File.Exists(path) ? LoadSingleSprite(path) : null;
        }

        private static Sprite[] LoadSprites(string path, string namePrefix)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            var found = new List<Sprite>();
            foreach (var asset in assets)
            {
                if (asset is Sprite sprite && (sprite.name == namePrefix || sprite.name.StartsWith(namePrefix + "_", StringComparison.Ordinal)))
                {
                    found.Add(sprite);
                }
            }

            found.Sort((a, b) => ExtractFrameIndex(a.name).CompareTo(ExtractFrameIndex(b.name)));
            return found.ToArray();
        }

        private static int ExtractFrameIndex(string spriteName)
        {
            int underscore = spriteName.LastIndexOf('_');
            if (underscore < 0 || underscore == spriteName.Length - 1)
            {
                return 0;
            }

            return int.TryParse(spriteName.Substring(underscore + 1), out int index) ? index : 0;
        }
    }
}
