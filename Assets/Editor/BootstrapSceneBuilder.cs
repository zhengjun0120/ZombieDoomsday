// @trace DR-33 DR-23 AC-B1-10
namespace ZombieDoomsday.EditorTools
{
    using System.Collections.Generic;
    using System.IO;
    using UnityEditor;
    using UnityEditor.SceneManagement;
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.UI;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Config;
    using ZombieDoomsday.DebugUI;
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
            camera.orthographicSize = 10f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.12f, 1f);

            var hud = BuildHud();
            var bootGo = new GameObject("Boot");
            var root = bootGo.AddComponent<CompositionRoot>();
            WireRoot(root, sessionConfig, inputConfig, camera, hud);

            EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static DebugHudView BuildHud()
        {
            var canvasGo = new GameObject("DebugHud");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            var hud = canvasGo.AddComponent<DebugHudView>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var phaseText = CreateText(canvasGo.transform, font, "PhaseText", new Vector2(20f, -20f), 30);
            var timeText = CreateText(canvasGo.transform, font, "TimeText", new Vector2(20f, -60f), 30);
            var hintText = CreateText(canvasGo.transform, font, "HintText", new Vector2(20f, -100f), 24);

            var serialized = new SerializedObject(hud);
            serialized.FindProperty("phaseText").objectReferenceValue = phaseText;
            serialized.FindProperty("timeText").objectReferenceValue = timeText;
            serialized.FindProperty("hintText").objectReferenceValue = hintText;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return hud;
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
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(900f, fontSize + 8f);
            return text;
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
    }
}
