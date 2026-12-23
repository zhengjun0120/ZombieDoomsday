// @trace DR-33(继承) DR-34 DR-44 DR-59 SYS-01 SYS-03 SYS-04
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
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Player;
    using ZombieDoomsday.Gameplay.Rounds;
    using ZombieDoomsday.Gameplay.Weapons;
    using ZombieDoomsday.Gameplay.Zombies;
    using ZombieDoomsday.Input;
    using ZombieDoomsday.Session;

    /// <summary>
    /// One-click builder for the combat-loop scene: ensures placeholder config assets,
    /// generates Zombie/Bullet prefabs and Combat.unity (tilemap room, player, HUD,
    /// CombatDirector) and registers the scene at index 0 of the build settings.
    /// Idempotent; does not touch P0 prototype files or the Bootstrap scene.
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

        private const string ArtP0 = "Assets/Art/P0";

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

            Sprite playerIdle = LoadSingleSprite(ArtP0 + "/Characters/chr_player_idle_up.png");
            Sprite[] playerWalk = LoadSprites(ArtP0 + "/Characters/chr_player_walk_up.png", "chr_player_walk_up");
            Sprite[] zombieWalk = LoadSprites(ArtP0 + "/Characters/zmb_normal_walk_up.png", "zmb_normal_walk_up");
            Sprite[] zombieAttack = LoadSprites(ArtP0 + "/Characters/zmb_normal_attack_up.png", "zmb_normal_attack_up");
            Sprite bulletSprite = LoadSingleSprite(ArtP0 + "/Projectiles/prj_bullet.png");
            Sprite buyPointSprite = LoadOptionalSingleSprite(ArtP0 + "/Props/prop_weapon_buy.png");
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
            BuildScene(sessionConfig, inputConfig, playerConfig, weaponConfig, rifleConfig, zombieConfig, roundConfig,
                playerIdle, playerWalk, zombiePrefab, bulletPrefab, buyPointSprite, floorTile, wallTile);

            AddSceneToBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Combat] combat scene generated: " + ScenePath);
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

        private static void SetSpriteArray(SerializedProperty property, Sprite[] sprites)
        {
            property.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }

        // ---------------------------------------------------------------- scene

        private static void BuildScene(
            SessionConfigAsset sessionConfig,
            InputConfigAsset inputConfig,
            PlayerConfigAsset playerConfig,
            WeaponConfigAsset weaponConfig,
            WeaponConfigAsset rifleConfig,
            ZombieConfigAsset zombieConfig,
            RoundConfigAsset roundConfig,
            Sprite playerIdle,
            Sprite[] playerWalk,
            ZombieView zombiePrefab,
            BulletView bulletPrefab,
            Sprite buyPointSprite,
            Tile floorTile,
            Tile wallTile)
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
            camera.orthographicSize = 8f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.12f, 1f);

            // Debug HUD (phase / time / hints) - same layout as the bootstrap scene.
            var debugHudGo = new GameObject("DebugHud");
            var debugCanvas = debugHudGo.AddComponent<Canvas>();
            debugCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var debugScaler = debugHudGo.AddComponent<CanvasScaler>();
            debugScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            debugScaler.referenceResolution = new Vector2(1920f, 1080f);
            debugHudGo.AddComponent<GraphicRaycaster>();
            var debugHud = debugHudGo.AddComponent<DebugHudView>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var debugSerialized = new SerializedObject(debugHud);
            debugSerialized.FindProperty("phaseText").objectReferenceValue = CreateText(debugHudGo.transform, font, "PhaseText", new Vector2(20f, -20f), 30, TextAnchor.UpperLeft);
            debugSerialized.FindProperty("timeText").objectReferenceValue = CreateText(debugHudGo.transform, font, "TimeText", new Vector2(20f, -60f), 30, TextAnchor.UpperLeft);
            debugSerialized.FindProperty("hintText").objectReferenceValue = CreateText(debugHudGo.transform, font, "HintText", new Vector2(20f, -100f), 24, TextAnchor.UpperLeft);
            debugSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Combat HUD (round / health / weapon / hint) top-right.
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

            combatSerialized.FindProperty("roundText").objectReferenceValue = roundText;
            combatSerialized.FindProperty("healthText").objectReferenceValue = healthText;
            combatSerialized.FindProperty("weaponText").objectReferenceValue = weaponText;
            combatSerialized.FindProperty("scoreText").objectReferenceValue = scoreText;
            combatSerialized.FindProperty("goldText").objectReferenceValue = goldText;
            combatSerialized.FindProperty("promptText").objectReferenceValue = promptText;
            combatSerialized.FindProperty("hintText").objectReferenceValue = hintText;
            combatSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Room: 26x14 incl. 1-tile wall ring; interior 24x12.
            BuildRoom(floorTile, wallTile);

            // Player at world origin.
            var playerGo = new GameObject("Player");
            var playerRenderer = playerGo.AddComponent<SpriteRenderer>();
            playerRenderer.sprite = playerIdle;
            playerRenderer.sortingOrder = 10;

            var playerBody = playerGo.AddComponent<Rigidbody2D>();
            playerBody.gravityScale = 0f;
            playerBody.freezeRotation = true;
            playerBody.interpolation = RigidbodyInterpolation2D.Interpolate;

            var playerCollider = playerGo.AddComponent<CircleCollider2D>();
            playerCollider.radius = 0.35f;

            var playerView = playerGo.AddComponent<PlayerView>();
            var playerSerialized = new SerializedObject(playerView);
            playerSerialized.FindProperty("body").objectReferenceValue = playerBody;
            playerSerialized.FindProperty("spriteRenderer").objectReferenceValue = playerRenderer;
            playerSerialized.FindProperty("idleSprite").objectReferenceValue = playerIdle;
            SetSpriteArray(playerSerialized.FindProperty("walkSprites"), playerWalk);
            playerSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Spawn points inside the room corners.
            Vector2[] spawnPositions =
            {
                new Vector2(-10.5f, 4.5f),
                new Vector2(9.5f, 4.5f),
                new Vector2(9.5f, -4.5f),
                new Vector2(-10.5f, -4.5f)
            };
            var spawnPointTransforms = new Transform[spawnPositions.Length];
            for (int i = 0; i < spawnPositions.Length; i++)
            {
                var spawnGo = new GameObject("SpawnPoint_" + i);
                spawnGo.transform.position = new Vector3(spawnPositions[i].x, spawnPositions[i].y, 0f);
                spawnPointTransforms[i] = spawnGo.transform;
            }

            // Weapon purchase point (visual + proximity interaction only, no collider).
            var buyPointGo = new GameObject("WeaponBuyPoint");
            buyPointGo.transform.position = new Vector3(7.5f, 4.5f, 0f);
            var buyPointRenderer = buyPointGo.AddComponent<SpriteRenderer>();
            buyPointRenderer.sprite = buyPointSprite; // null -> runtime placeholder square
            buyPointRenderer.sortingOrder = 8;
            var buyPointView = buyPointGo.AddComponent<WeaponPurchasePointView>();
            var buyPointSerialized = new SerializedObject(buyPointView);
            buyPointSerialized.FindProperty("spriteRenderer").objectReferenceValue = buyPointRenderer;
            buyPointSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Interaction controller registered with the buy point.
            var interactionGo = new GameObject("Interaction");
            var interactionController = interactionGo.AddComponent<InteractionController>();
            var interactionSerialized = new SerializedObject(interactionController);
            var interactablesProp = interactionSerialized.FindProperty("interactables");
            interactablesProp.arraySize = 1;
            interactablesProp.GetArrayElementAtIndex(0).objectReferenceValue = buyPointView;
            interactionSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Combat director.
            var combatGo = new GameObject("Combat");
            var director = combatGo.AddComponent<CombatDirector>();
            var directorSerialized = new SerializedObject(director);
            directorSerialized.FindProperty("playerConfig").objectReferenceValue = playerConfig;
            directorSerialized.FindProperty("zombieConfig").objectReferenceValue = zombieConfig;
            directorSerialized.FindProperty("roundConfig").objectReferenceValue = roundConfig;
            directorSerialized.FindProperty("buyPointWeaponConfig").objectReferenceValue = rifleConfig;
            var weaponsProp = directorSerialized.FindProperty("initialWeapons");
            weaponsProp.arraySize = 1;
            weaponsProp.GetArrayElementAtIndex(0).objectReferenceValue = weaponConfig;
            directorSerialized.FindProperty("playerView").objectReferenceValue = playerView;
            directorSerialized.FindProperty("zombiePrefab").objectReferenceValue = zombiePrefab;
            directorSerialized.FindProperty("bulletPrefab").objectReferenceValue = bulletPrefab;
            var spawnProp = directorSerialized.FindProperty("spawnPoints");
            spawnProp.arraySize = spawnPointTransforms.Length;
            for (int i = 0; i < spawnPointTransforms.Length; i++)
            {
                spawnProp.GetArrayElementAtIndex(i).objectReferenceValue = spawnPointTransforms[i];
            }

            directorSerialized.FindProperty("hud").objectReferenceValue = combatHud;
            directorSerialized.FindProperty("purchasePointView").objectReferenceValue = buyPointView;
            directorSerialized.FindProperty("interactionController").objectReferenceValue = interactionController;
            directorSerialized.ApplyModifiedPropertiesWithoutUndo();

            combatSerialized.FindProperty("director").objectReferenceValue = director;
            combatSerialized.ApplyModifiedPropertiesWithoutUndo();

            // Composition root.
            var bootGo = new GameObject("Boot");
            var root = bootGo.AddComponent<CompositionRoot>();
            var rootSerialized = new SerializedObject(root);
            rootSerialized.FindProperty("sessionConfig").objectReferenceValue = sessionConfig;
            rootSerialized.FindProperty("inputConfig").objectReferenceValue = inputConfig;
            rootSerialized.FindProperty("mainCamera").objectReferenceValue = camera;
            rootSerialized.FindProperty("debugHud").objectReferenceValue = debugHud;
            rootSerialized.ApplyModifiedPropertiesWithoutUndo();

            EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void BuildRoom(Tile floorTile, Tile wallTile)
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

            for (int x = -13; x <= 12; x++)
            {
                for (int y = -7; y <= 6; y++)
                {
                    bool isWall = x == -13 || x == 12 || y == -7 || y == 6;
                    var cell = new Vector3Int(x, y, 0);
                    if (isWall)
                    {
                        wallsMap.SetTile(cell, wallTile);
                    }
                    else
                    {
                        floorMap.SetTile(cell, floorTile);
                    }
                }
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
