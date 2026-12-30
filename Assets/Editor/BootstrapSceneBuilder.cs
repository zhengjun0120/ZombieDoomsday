// @trace DR-33 DR-23 AC-B1-10
namespace ZombieDoomsday.EditorTools
{
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.Tilemaps;
    using UnityEngine.UI;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Config;
    using ZombieDoomsday.DebugUI;
    using ZombieDoomsday.Gameplay.P0;
    using ZombieDoomsday.Input;
    using ZombieDoomsday.Session;

    /// <summary>
    /// One-click bootstrap generator: creates the two config assets, builds the
    /// Bootstrap scene (Boot + EventSystem + camera + debug HUD) and registers the
    /// scene at index 0 of the build settings. Idempotent - rerun any time.
    /// </summary>
    public static class BootstrapSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Bootstrap.unity";
        private const string ConfigsFolder = "Assets/Configs";
        private const string SessionConfigPath = ConfigsFolder + "/SessionConfig.asset";
        private const string InputConfigPath = ConfigsFolder + "/InputConfig.asset";

        private const string P0ArtRoot = "Assets/Art/P0";
        private const string PlayerIdlePath = P0ArtRoot + "/Characters/chr_player_idle_up.png";
        private const string PlayerWalkPath = P0ArtRoot + "/Characters/chr_player_walk_up.png";
        private const string ZombieWalkPath = P0ArtRoot + "/Characters/zmb_normal_walk_up.png";
        private const string ZombieAttackPath = P0ArtRoot + "/Characters/zmb_normal_attack_up.png";
        private const string BulletPath = P0ArtRoot + "/Projectiles/prj_bullet.png";
        private const string FloorTilePath = P0ArtRoot + "/Environment/Tiles/FloorTile.asset";
        private const string WallTilePath = P0ArtRoot + "/Environment/Tiles/WallTile.asset";

        [MenuItem("ZombieDoomsday/Bootstrap/Generate Scene And Configs")]
        public static void GenerateAll()
        {
            var sessionConfig = EnsureSessionConfig();
            var inputConfig = EnsureInputConfig();
            BuildScene(sessionConfig, inputConfig);
            AddSceneToBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Config] bootstrap scene generated: " + ScenePath);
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

        private static void SetConfigId(RuntimeConfigAsset asset, string configId)
        {
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("configId").stringValue = configId;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildScene(SessionConfigAsset sessionConfig, InputConfigAsset inputConfig)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<StandaloneInputModule>();

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 7f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.12f, 1f);
            cameraGo.transform.position = new Vector3(
                P0PrototypeLayout.RoomCenter.x,
                P0PrototypeLayout.RoomCenter.y,
                -10f);

            var hud = BuildHud(out var p0Hud);
            BuildRoom();
            CreateP0Runner(p0Hud);
            var bootGo = new GameObject("Boot");
            var root = bootGo.AddComponent<CompositionRoot>();
            WireRoot(root, sessionConfig, inputConfig, camera, hud);

            EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static DebugHudView BuildHud(out P0HudView p0Hud)
        {
            var canvasGo = new GameObject("DebugHud");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            var hud = canvasGo.AddComponent<DebugHudView>();
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/fusion-pixel-12px-proportional-zh_hans.ttf");

            var phaseText = CreateText(canvasGo.transform, font, "PhaseText", new Vector2(20f, -20f), 30);
            var timeText = CreateText(canvasGo.transform, font, "TimeText", new Vector2(20f, -60f), 30);
            var hintText = CreateText(canvasGo.transform, font, "HintText", new Vector2(20f, -100f), 24);

            var serialized = new SerializedObject(hud);
            serialized.FindProperty("phaseText").objectReferenceValue = phaseText;
            serialized.FindProperty("timeText").objectReferenceValue = timeText;
            serialized.FindProperty("hintText").objectReferenceValue = hintText;
            serialized.FindProperty("showDebugOverlay").boolValue = true; // keep the P0 acceptance debug HUD visible
            serialized.ApplyModifiedPropertiesWithoutUndo();

            p0Hud = BuildP0Hud(canvasGo, font);
            return hud;
        }

        private static P0HudView BuildP0Hud(GameObject canvasGo, Font font)
        {
            var view = canvasGo.AddComponent<P0HudView>();

            var roundText = CreateHudText(
                canvasGo.transform, font, "RoundText", "ROUND 1", 30, TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f),
                new Vector2(600f, 48f), new Color(0.95f, 0.71f, 0.25f, 1f));
            var healthText = CreateHudText(
                canvasGo.transform, font, "HealthText", "HP 100 / 100", 30, TextAnchor.LowerLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 32f),
                new Vector2(500f, 48f), Color.white);
            var ammoText = CreateHudText(
                canvasGo.transform, font, "AmmoText", "AMMO 12 / 12", 30, TextAnchor.LowerRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 32f),
                new Vector2(500f, 48f), Color.white);
            var weaponText = CreateHudText(
                canvasGo.transform, font, "WeaponText", "PISTOL", 22, TextAnchor.LowerRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-32f, 84f),
                new Vector2(500f, 32f), new Color(0.75f, 0.8f, 0.86f, 1f));

            CreateHudText(
                canvasGo.transform, font, "ControlHintText", "WASD MOVE   LMB FIRE   R RELOAD", 18, TextAnchor.LowerCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f),
                new Vector2(1000f, 30f), new Color(0.62f, 0.68f, 0.75f, 1f));

            var serialized = new SerializedObject(view);
            serialized.FindProperty("roundText").objectReferenceValue = roundText;
            serialized.FindProperty("healthText").objectReferenceValue = healthText;
            serialized.FindProperty("ammoText").objectReferenceValue = ammoText;
            serialized.FindProperty("weaponText").objectReferenceValue = weaponText;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static Text CreateHudText(
            Transform parent,
            Font font,
            string objectName,
            string initialText,
            int fontSize,
            TextAnchor alignment,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPosition,
            Vector2 sizeDelta,
            Color color)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.text = initialText;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(1f, -1f);

            var rect = text.rectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
            return text;
        }

        private static Text CreateText(Transform parent, Font font, string objectName, Vector2 anchoredPosition, int fontSize)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.UpperLeft;
            text.raycastTarget = false;
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(900f, fontSize + 8f);
            return text;
        }

        private static void BuildRoom()
        {
            var floorTile = AssetDatabase.LoadAssetAtPath<Tile>(FloorTilePath);
            var wallTile = AssetDatabase.LoadAssetAtPath<Tile>(WallTilePath);
            if (floorTile == null || wallTile == null)
            {
                throw new System.InvalidOperationException(
                    "P0 tile assets missing; expected " + FloorTilePath + " and " + WallTilePath);
            }

            var gridGo = new GameObject("P0 Room");
            var grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            var floorGo = new GameObject("Floor");
            floorGo.transform.SetParent(gridGo.transform, false);
            var floorMap = floorGo.AddComponent<Tilemap>();
            var floorRenderer = floorGo.AddComponent<TilemapRenderer>();
            floorRenderer.sortingOrder = -10;

            var wallGo = new GameObject("Walls");
            wallGo.transform.SetParent(gridGo.transform, false);
            var wallMap = wallGo.AddComponent<Tilemap>();
            var wallRenderer = wallGo.AddComponent<TilemapRenderer>();
            wallRenderer.sortingOrder = -5;

            for (int y = 0; y < P0PrototypeLayout.FloorHeight; y++)
            {
                for (int x = 0; x < P0PrototypeLayout.FloorWidth; x++)
                {
                    floorMap.SetTile(new Vector3Int(x, y, 0), floorTile);
                }
            }

            for (int y = -1; y <= P0PrototypeLayout.FloorHeight; y++)
            {
                for (int x = -1; x <= P0PrototypeLayout.FloorWidth; x++)
                {
                    bool isWall = x == -1 || x == P0PrototypeLayout.FloorWidth
                        || y == -1 || y == P0PrototypeLayout.FloorHeight;
                    if (isWall)
                    {
                        wallMap.SetTile(new Vector3Int(x, y, 0), wallTile);
                    }
                }
            }

            wallGo.AddComponent<TilemapCollider2D>();
        }

        private static P0PrototypeRunner CreateP0Runner(P0HudView p0Hud)
        {
            var go = new GameObject("P0 Prototype");
            var runner = go.AddComponent<P0PrototypeRunner>();

            var serialized = new SerializedObject(runner);
            serialized.FindProperty("playerIdleSprite").objectReferenceValue = LoadP0Sprite(PlayerIdlePath);
            SetSpriteArray(serialized, "playerWalkSprites", LoadP0Sprites(PlayerWalkPath));
            SetSpriteArray(serialized, "zombieWalkSprites", LoadP0Sprites(ZombieWalkPath));
            SetSpriteArray(serialized, "zombieAttackSprites", LoadP0Sprites(ZombieAttackPath));
            serialized.FindProperty("bulletSprite").objectReferenceValue = LoadP0Sprite(BulletPath);
            serialized.FindProperty("hud").objectReferenceValue = p0Hud;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return runner;
        }

        private static Sprite LoadP0Sprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new System.InvalidOperationException("P0 sprite missing: " + path);
            }

            return sprite;
        }

        private static Sprite[] LoadP0Sprites(string path)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>()
                .OrderBy(sprite => sprite.name)
                .ToArray();
            if (sprites.Length == 0)
            {
                throw new System.InvalidOperationException("P0 sliced sprites missing: " + path);
            }

            return sprites;
        }

        private static void SetSpriteArray(SerializedObject serialized, string propertyName, Sprite[] sprites)
        {
            var property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                throw new System.InvalidOperationException("Serialized property not found: " + propertyName);
            }

            property.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }

        private static void WireRoot(
            CompositionRoot root,
            SessionConfigAsset sessionConfig,
            InputConfigAsset inputConfig,
            Camera camera,
            DebugHudView hud)
        {
            var serialized = new SerializedObject(root);
            serialized.FindProperty("sessionConfig").objectReferenceValue = sessionConfig;
            serialized.FindProperty("inputConfig").objectReferenceValue = inputConfig;
            serialized.FindProperty("mainCamera").objectReferenceValue = camera;
            serialized.FindProperty("debugHud").objectReferenceValue = hud;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
    }
}
