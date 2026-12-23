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
    /// assets (including MapConfig), generates Zombie/Bullet prefabs and Combat.unity with a
    /// two-area map (A + locked B, one door, four boarded spawn hatches), HUDs and the
    /// CombatDirector wiring. Idempotent; does not touch P0 prototype files or Bootstrap.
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
        private const string RoundConfigPath = ConfigsFolder + "/RoundConfig.asset";
        private const string MapConfigPath = ConfigsFolder + "/MapConfig.asset";

        private const string DrinkHealthConfigPath = ConfigsFolder + "/DrinkHealthConfig.asset";
        private const string DrinkFireRateConfigPath = ConfigsFolder + "/DrinkFireRateConfig.asset";
        private const string DrinkReloadConfigPath = ConfigsFolder + "/DrinkReloadConfig.asset";
        private const string DrinkMoveSpeedConfigPath = ConfigsFolder + "/DrinkMoveSpeedConfig.asset";
        private const string DrinkDamageConfigPath = ConfigsFolder + "/DrinkDamageConfig.asset";
        private const string UpgradeStationConfigPath = ConfigsFolder + "/UpgradeStationConfig.asset";
        private const string MysteryBoxConfigPath = ConfigsFolder + "/MysteryBoxConfig.asset";
        private const string ReviveConfigPath = ConfigsFolder + "/ReviveConfig.asset";
        private const string DropConfigPath = ConfigsFolder + "/DropConfig.asset";

        private const string ArtP0 = "Assets/Art/P0";

        // Grid (tile cells cover world [c, c+1), centres at c + 0.5).
        private const int GridOriginX = -16;
        private const int GridOriginY = -8;
        private const int GridWidth = 48;
        private const int GridHeight = 16;

        private static readonly string[] HatchIds = { "hatch_a_1", "hatch_a_2", "hatch_b_1", "hatch_b_2" };
        private static readonly string[] HatchAreas = { "area_a", "area_a", "area_b", "area_b" };
        private static readonly Vector2Int[] HatchExitCells = { new Vector2Int(-13, 2), new Vector2Int(-13, -3), new Vector2Int(29, 2), new Vector2Int(29, -3) };
        // World-space anchor points, aligned to tile-cell centres (hatch cells span [c, c+1),
        // so a cell at y=2 has its centre at y=2.5). Spawn sits in the pocket centre;
        // tear sits 0.8 units outside the hatch blocker.
        private static readonly Vector2[] HatchSpawnPositions = { new Vector2(-14.5f, 2.5f), new Vector2(-14.5f, -2.5f), new Vector2(30.5f, 2.5f), new Vector2(30.5f, -2.5f) };
        private static readonly Vector2[] HatchTearPositions = { new Vector2(-13.8f, 2.5f), new Vector2(-13.8f, -2.5f), new Vector2(30.8f, 2.5f), new Vector2(30.8f, -2.5f) };

        private static readonly Vector2Int[] DoorCells = { new Vector2Int(12, -1), new Vector2Int(12, 0) };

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
            public ZombieConfigAsset zombieConfig;
            public RoundConfigAsset roundConfig;
            public MapConfigAsset mapConfig;
            public DrinkConfigAsset[] drinkConfigs;
            public UpgradeStationConfigAsset upgradeStationConfig;
            public MysteryBoxConfigAsset mysteryBoxConfig;
            public ReviveConfigAsset reviveConfig;
            public DropConfigAsset dropConfig;
            public Sprite playerIdle;
            public Sprite[] playerWalk;
            public ZombieView zombiePrefab;
            public BulletView bulletPrefab;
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
            var zombieConfig = EnsureAsset<ZombieConfigAsset>(ZombieConfigPath, "zombie.normal");
            var roundConfig = EnsureRoundConfig();
            var mapConfig = EnsureMapConfig();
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
                zombieConfig = zombieConfig,
                roundConfig = roundConfig,
                mapConfig = mapConfig,
                drinkConfigs = drinkConfigs,
                upgradeStationConfig = upgradeStationConfig,
                mysteryBoxConfig = mysteryBoxConfig,
                reviveConfig = reviveConfig,
                dropConfig = dropConfig,
                playerIdle = playerIdle,
                playerWalk = playerWalk,
                zombiePrefab = zombiePrefab,
                bulletPrefab = bulletPrefab,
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

        [MenuItem("ZombieDoomsday/Bootstrap/Validate Configs")]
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

        private static MapConfigAsset EnsureMapConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<MapConfigAsset>(MapConfigPath);
            MapDefinition old = existing != null ? existing.ToDefinition() : null;

            var asset = existing;
            if (asset == null)
            {
                EnsureFolder(ConfigsFolder);
                asset = ScriptableObject.CreateInstance<MapConfigAsset>();
                var createSerialized = new SerializedObject(asset);
                createSerialized.FindProperty("configId").stringValue = "map.standard";
                createSerialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(asset, MapConfigPath);
            }

            bool[] walkable = BuildInitialWalkable();
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("gridWidth").intValue = GridWidth;
            serialized.FindProperty("gridHeight").intValue = GridHeight;
            serialized.FindProperty("gridOriginX").intValue = GridOriginX;
            serialized.FindProperty("gridOriginY").intValue = GridOriginY;

            var walkProp = serialized.FindProperty("initialWalkable");
            walkProp.arraySize = walkable.Length;
            for (int i = 0; i < walkable.Length; i++)
            {
                walkProp.GetArrayElementAtIndex(i).boolValue = walkable[i];
            }

            var areasProp = serialized.FindProperty("areas");
            areasProp.arraySize = 2;
            var areaA = areasProp.GetArrayElementAtIndex(0);
            areaA.FindPropertyRelative("id").stringValue = "area_a";
            areaA.FindPropertyRelative("displayName").stringValue = "A Lobby";
            areaA.FindPropertyRelative("initiallyUnlocked").boolValue = true;
            var areaB = areasProp.GetArrayElementAtIndex(1);
            areaB.FindPropertyRelative("id").stringValue = "area_b";
            areaB.FindPropertyRelative("displayName").stringValue = "B Storage";
            areaB.FindPropertyRelative("initiallyUnlocked").boolValue = false;

            var doorsProp = serialized.FindProperty("doors");
            doorsProp.arraySize = 1;
            var door = doorsProp.GetArrayElementAtIndex(0);
            door.FindPropertyRelative("id").stringValue = "door_a_b";
            door.FindPropertyRelative("label").stringValue = "A-B Door";
            door.FindPropertyRelative("price").intValue = FindOldDoorPrice(old, "door_a_b", 750);
            door.FindPropertyRelative("unlocksAreaId").stringValue = "area_b";
            var doorCellsProp = door.FindPropertyRelative("gridCells");
            doorCellsProp.arraySize = DoorCells.Length;
            for (int i = 0; i < DoorCells.Length; i++)
            {
                SetCell(doorCellsProp.GetArrayElementAtIndex(i), DoorCells[i]);
            }

            var hatchesProp = serialized.FindProperty("hatches");
            hatchesProp.arraySize = HatchIds.Length;
            for (int i = 0; i < HatchIds.Length; i++)
            {
                var hatch = hatchesProp.GetArrayElementAtIndex(i);
                hatch.FindPropertyRelative("id").stringValue = HatchIds[i];
                hatch.FindPropertyRelative("areaId").stringValue = HatchAreas[i];
                SetCell(hatch.FindPropertyRelative("exitCell"), HatchExitCells[i]);
                SetVector2(hatch.FindPropertyRelative("spawnPosition"), HatchSpawnPositions[i]);
                SetVector2(hatch.FindPropertyRelative("tearPosition"), HatchTearPositions[i]);

                HatchDefinition previous;
                if (TryFindOldHatch(old, HatchIds[i], out previous))
                {
                    hatch.FindPropertyRelative("maxBoards").intValue = previous.MaxBoards;
                    hatch.FindPropertyRelative("tearSecondsPerPlank").floatValue = previous.TearSecondsPerPlank;
                    hatch.FindPropertyRelative("repairSecondsPerPlank").floatValue = previous.RepairSecondsPerPlank;
                    hatch.FindPropertyRelative("repairScore").intValue = previous.RepairScore;
                    hatch.FindPropertyRelative("interactionRadius").floatValue = previous.InteractionRadius;
                }
                else
                {
                    hatch.FindPropertyRelative("maxBoards").intValue = 6;
                    hatch.FindPropertyRelative("tearSecondsPerPlank").floatValue = 2.5f;
                    hatch.FindPropertyRelative("repairSecondsPerPlank").floatValue = 1.5f;
                    hatch.FindPropertyRelative("repairScore").intValue = 10;
                    hatch.FindPropertyRelative("interactionRadius").floatValue = 1.7f;
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static int FindOldDoorPrice(MapDefinition old, string doorId, int fallback)
        {
            if (old == null)
            {
                return fallback;
            }

            for (int i = 0; i < old.Doors.Length; i++)
            {
                if (old.Doors[i].Id == doorId)
                {
                    return old.Doors[i].Price;
                }
            }

            return fallback;
        }

        private static bool TryFindOldHatch(MapDefinition old, string hatchId, out HatchDefinition definition)
        {
            if (old != null)
            {
                for (int i = 0; i < old.Hatches.Length; i++)
                {
                    if (old.Hatches[i].Id == hatchId)
                    {
                        definition = old.Hatches[i];
                        return true;
                    }
                }
            }

            definition = default;
            return false;
        }

        private static void SetCell(SerializedProperty property, Vector2Int cell)
        {
            property.FindPropertyRelative("x").intValue = cell.x - GridOriginX;
            property.FindPropertyRelative("y").intValue = cell.y - GridOriginY;
        }

        private static void SetVector2(SerializedProperty property, Vector2 value)
        {
            property.FindPropertyRelative("x").floatValue = value.x;
            property.FindPropertyRelative("y").floatValue = value.y;
        }

        // ---------------------------------------------------------------- map layout (tile-cell space)

        private static bool IsAreaA(int x, int y)
        {
            return x >= -12 && x <= 11 && y >= -6 && y <= 5;
        }

        private static bool IsAreaB(int x, int y)
        {
            return x >= 13 && x <= 28 && y >= -6 && y <= 5;
        }

        private static bool IsDoorCell(int x, int y)
        {
            return x == 12 && (y == -1 || y == 0);
        }

        private static bool IsHatchCell(int x, int y)
        {
            return (x == -13 && (y == 2 || y == -3)) || (x == 29 && (y == 2 || y == -3));
        }

        private static bool IsPocket(int x, int y)
        {
            if (x >= -15 && x <= -14 && ((y >= 1 && y <= 3) || (y >= -4 && y <= -2)))
            {
                return true;
            }

            return x >= 30 && x <= 31 && ((y >= 1 && y <= 3) || (y >= -4 && y <= -2));
        }

        private static bool IsWallCell(int x, int y)
        {
            if (IsAreaA(x, y) || IsAreaB(x, y) || IsDoorCell(x, y) || IsHatchCell(x, y) || IsPocket(x, y))
            {
                return false;
            }

            return x >= -13 && x <= 29 && y >= -7 && y <= 6;
        }

        private static bool[] BuildInitialWalkable()
        {
            var walkable = new bool[GridWidth * GridHeight];
            for (int x = -16; x <= 31; x++)
            {
                for (int y = -8; y <= 7; y++)
                {
                    bool open = IsAreaA(x, y) || IsAreaB(x, y) || IsPocket(x, y);
                    if (!open)
                    {
                        continue;
                    }

                    int ix = x - GridOriginX;
                    int iy = y - GridOriginY;
                    if (ix >= 0 && ix < GridWidth && iy >= 0 && iy < GridHeight)
                    {
                        walkable[iy * GridWidth + ix] = true;
                    }
                }
            }

            return walkable;
        }

        // ---------------------------------------------------------------- prefabs

        private static ZombieView BuildZombiePrefab(Sprite[] walkSprites, Sprite[] attackSprites)
        {
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(PrefabFolder);

            var go = new GameObject("Zombie");
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = walkSprites[0];
            renderer.sortingOrder = 9;

            var body = go.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            var collider = go.AddComponent<CircleCollider2D>();
            collider.radius = 0.32f;

            var view = go.AddComponent<ZombieView>();
            var serialized = new SerializedObject(view);
            serialized.FindProperty("body").objectReferenceValue = body;
            serialized.FindProperty("spriteRenderer").objectReferenceValue = renderer;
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
            cameraGo.transform.position = new Vector3(7.5f, -0.5f, -10f);
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 14f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.12f, 1f);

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
            combatSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Two-area room: A (24x12) + B (16x12) behind one door; four hatches on outer walls.
            BuildMapTiles(inputs.floorTile, inputs.wallTile);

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

            // Door A-B at world (12.5, 0) covering two cells (12,-1) and (12,0).
            var doorGo = new GameObject("Door_A_B");
            doorGo.transform.position = new Vector3(12.5f, 0f, 0f);
            var doorRenderer = doorGo.AddComponent<SpriteRenderer>();
            doorRenderer.sprite = inputs.doorClosed;
            doorRenderer.sortingOrder = 5;
            var doorCollider = doorGo.AddComponent<BoxCollider2D>();
            doorCollider.size = new Vector2(1f, 2f);
            var doorView = doorGo.AddComponent<DoorView>();
            var doorSerialized = new SerializedObject(doorView);
            doorSerialized.FindProperty("doorId").stringValue = "door_a_b";
            doorSerialized.FindProperty("spriteRenderer").objectReferenceValue = doorRenderer;
            doorSerialized.FindProperty("blockingCollider").objectReferenceValue = doorCollider;
            doorSerialized.FindProperty("closedSprite").objectReferenceValue = inputs.doorClosed;
            doorSerialized.FindProperty("openSprite").objectReferenceValue = inputs.doorOpen;
            doorSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Spawn hatches: visual + blocker collider + 6 plank children; no blocking collider besides the blocker.
            var hatchViews = new SpawnHatchView[HatchIds.Length];
            for (int h = 0; h < HatchIds.Length; h++)
            {
                Vector2Int cell = HatchExitCells[h];
                var hatchGo = new GameObject("SpawnHatch_" + HatchIds[h]);
                hatchGo.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);

                var hatchRenderer = hatchGo.AddComponent<SpriteRenderer>();
                hatchRenderer.sprite = inputs.hatchClosed;
                hatchRenderer.sortingOrder = 3;

                var blockerGo = new GameObject("BoardBlocker");
                blockerGo.transform.SetParent(hatchGo.transform, false);
                var blockerCollider = blockerGo.AddComponent<BoxCollider2D>();
                blockerCollider.size = new Vector2(1f, 1f);

                var plankRenderers = new SpriteRenderer[6];
                for (int p = 0; p < 6; p++)
                {
                    var plankGo = new GameObject("Plank_" + p);
                    plankGo.transform.SetParent(hatchGo.transform, false);
                    plankGo.transform.localPosition = new Vector3(0f, -0.4f + p * 0.16f, 0f);
                    plankGo.transform.localScale = new Vector3(0.78f, 0.16f, 1f);
                    var plankRenderer = plankGo.AddComponent<SpriteRenderer>();
                    plankRenderer.sprite = inputs.plankSprite;
                    plankRenderer.sortingOrder = 6;
                    plankRenderers[p] = plankRenderer;
                }

                var hatchView = hatchGo.AddComponent<SpawnHatchView>();
                var hatchSerialized = new SerializedObject(hatchView);
                hatchSerialized.FindProperty("hatchId").stringValue = HatchIds[h];
                hatchSerialized.FindProperty("spriteRenderer").objectReferenceValue = hatchRenderer;
                SetComponentArray(hatchSerialized.FindProperty("boardRenderers"), plankRenderers);
                hatchSerialized.FindProperty("boardBlockerCollider").objectReferenceValue = blockerCollider;
                hatchSerialized.FindProperty("closedSprite").objectReferenceValue = inputs.hatchClosed;
                hatchSerialized.FindProperty("openSprite").objectReferenceValue = inputs.hatchOpen;
                hatchSerialized.FindProperty("interactionRadius").floatValue = 1.7f;
                hatchSerialized.ApplyModifiedPropertiesWithoutUndo();
                hatchViews[h] = hatchView;
            }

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

            // Interaction controller: buy point + door + four hatches + five drink machines + upgrade station + mystery box.
            var interactionGo = new GameObject("Interaction");
            var interactionController = interactionGo.AddComponent<InteractionController>();
            var interactionSerialized = new SerializedObject(interactionController);
            var interactablesProp = interactionSerialized.FindProperty("interactables");
            interactablesProp.arraySize = 2 + hatchViews.Length + drinkViews.Length + 2;
            int interactableIndex = 0;
            interactablesProp.GetArrayElementAtIndex(interactableIndex++).objectReferenceValue = buyPointView;
            interactablesProp.GetArrayElementAtIndex(interactableIndex++).objectReferenceValue = doorView;
            for (int h = 0; h < hatchViews.Length; h++)
            {
                interactablesProp.GetArrayElementAtIndex(interactableIndex++).objectReferenceValue = hatchViews[h];
            }

            for (int d = 0; d < drinkViews.Length; d++)
            {
                interactablesProp.GetArrayElementAtIndex(interactableIndex++).objectReferenceValue = drinkViews[d];
            }

            interactablesProp.GetArrayElementAtIndex(interactableIndex++).objectReferenceValue = upgradeStationView;
            interactablesProp.GetArrayElementAtIndex(interactableIndex).objectReferenceValue = mysteryBoxView;

            interactionSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Combat director.
            var combatGo = new GameObject("Combat");
            var director = combatGo.AddComponent<CombatDirector>();
            var directorSerialized = new SerializedObject(director);
            directorSerialized.FindProperty("playerConfig").objectReferenceValue = inputs.playerConfig;
            directorSerialized.FindProperty("zombieConfig").objectReferenceValue = inputs.zombieConfig;
            directorSerialized.FindProperty("roundConfig").objectReferenceValue = inputs.roundConfig;
            directorSerialized.FindProperty("buyPointWeaponConfig").objectReferenceValue = inputs.rifleConfig;
            directorSerialized.FindProperty("mapConfig").objectReferenceValue = inputs.mapConfig;
            var weaponsProp = directorSerialized.FindProperty("initialWeapons");
            weaponsProp.arraySize = 1;
            weaponsProp.GetArrayElementAtIndex(0).objectReferenceValue = inputs.weaponConfig;
            directorSerialized.FindProperty("playerView").objectReferenceValue = playerView;
            directorSerialized.FindProperty("zombiePrefab").objectReferenceValue = inputs.zombiePrefab;
            directorSerialized.FindProperty("bulletPrefab").objectReferenceValue = inputs.bulletPrefab;
            directorSerialized.FindProperty("hud").objectReferenceValue = combatHud;
            directorSerialized.FindProperty("purchasePointView").objectReferenceValue = buyPointView;
            directorSerialized.FindProperty("interactionController").objectReferenceValue = interactionController;
            var doorViewsProp = directorSerialized.FindProperty("doorViews");
            doorViewsProp.arraySize = 1;
            doorViewsProp.GetArrayElementAtIndex(0).objectReferenceValue = doorView;
            var hatchViewsProp = directorSerialized.FindProperty("hatchViews");
            hatchViewsProp.arraySize = hatchViews.Length;
            for (int h = 0; h < hatchViews.Length; h++)
            {
                hatchViewsProp.GetArrayElementAtIndex(h).objectReferenceValue = hatchViews[h];
            }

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
            var drinkViewsProp = directorSerialized.FindProperty("drinkMachineViews");
            drinkViewsProp.arraySize = drinkViews.Length;
            for (int d = 0; d < drinkViews.Length; d++)
            {
                drinkViewsProp.GetArrayElementAtIndex(d).objectReferenceValue = drinkViews[d];
            }

            directorSerialized.FindProperty("upgradeStationView").objectReferenceValue = upgradeStationView;
            directorSerialized.FindProperty("mysteryBoxView").objectReferenceValue = mysteryBoxView;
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

            for (int x = -16; x <= 31; x++)
            {
                for (int y = -8; y <= 7; y++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    if (IsWallCell(x, y))
                    {
                        wallsMap.SetTile(cell, wallTile);
                    }
                    else if (IsAreaA(x, y) || IsAreaB(x, y) || IsDoorCell(x, y) || IsHatchCell(x, y) || IsPocket(x, y))
                    {
                        floorMap.SetTile(cell, floorTile);
                    }
                }
            }

            // In an editor script the physics shapes are not rebuilt by the player loop, so
            // the composite would be saved empty (no wall collision at runtime). Process the
            // pending tile changes and regenerate the composite geometry explicitly.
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
            existing.RemoveAll(s => s.path == ScenePath);
            existing.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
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
