// @trace FR-13-08 SYS-14 (UI system)
namespace ZombieDoomsday.UI
{
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.UI;
    using ZombieDoomsday.Gameplay.Combat;

    /// <summary>
    /// Main menu scene entry: builds a screen-space overlay with the title and two buttons
    /// (Start Game loads the Combat scene, Quit Game exits the application / stops play mode
    /// in the editor). The UI is constructed at runtime so the scene only needs one object;
    /// wording comes from HudTextConfigAsset (Menu fields) and refreshes on config edits.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MainMenuView : MonoBehaviour
    {
        [Tooltip("Optional HUD/menu text config; built-in Chinese defaults are used when empty.")]
        [SerializeField] private HudTextConfigAsset textConfig;

        private Text titleText;
        private Text subtitleText;
        private Text startLabel;
        private Text quitLabel;
        private Button startButton;
        private Button quitButton;
        private HudTextConfigAsset cachedTexts;
        private int cachedRevision = -1;
        private bool loading;

        public Button StartButton => startButton;
        public Button QuitButton => quitButton;

        private HudTextConfigAsset Texts => textConfig != null ? textConfig : HudTextConfigAsset.Default;

        private void Awake()
        {
            PrepareCamera();
            BuildUi();
            RefreshTexts(Texts);
        }

        private void Update()
        {
            HudTextConfigAsset texts = Texts;
            if (texts != cachedTexts || texts.Revision != cachedRevision)
            {
                RefreshTexts(texts);
            }
        }

        private static void PrepareCamera()
        {
            Color background = new Color(0.055f, 0.065f, 0.09f, 1f);
            Camera cam = Camera.main;
            if (cam == null)
            {
                var cameraGo = new GameObject("Main Menu Camera");
                cameraGo.tag = "MainCamera";
                cam = cameraGo.AddComponent<Camera>();
                cameraGo.AddComponent<AudioListener>();
            }

            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
        }

        private void BuildUi()
        {
            UiFactory.EnsureEventSystem();
            Canvas canvas = UiFactory.CreateCanvas("MainMenuCanvas", 10, transform);

            Image background = UiFactory.CreateImage("Background", canvas.transform, new Color(0.055f, 0.065f, 0.09f, 1f));
            UiFactory.Stretch(background.rectTransform);

            // Subtle horizontal bands as a placeholder backdrop (replaced when final art arrives).
            Image topBand = UiFactory.CreateImage("TopBand", canvas.transform, new Color(0.12f, 0.14f, 0.19f, 0.9f));
            UiFactory.Place(topBand.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1920f, 170f));

            Image bottomBand = UiFactory.CreateImage("BottomBand", canvas.transform, new Color(0.09f, 0.11f, 0.15f, 0.9f));
            UiFactory.Place(bottomBand.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1920f, 150f));

            titleText = UiFactory.CreateText("Title", canvas.transform, string.Empty, 72, new Color(1f, 0.9f, 0.62f, 1f), TextAnchor.MiddleCenter);
            UiFactory.Place(titleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(1200f, 110f));
            Shadow titleShadow = titleText.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            titleShadow.effectDistance = new Vector2(3f, -3f);

            subtitleText = UiFactory.CreateText("Subtitle", canvas.transform, "SURVIVE THE NIGHTS", 24, new Color(0.75f, 0.8f, 0.88f, 0.85f), TextAnchor.MiddleCenter);
            UiFactory.Place(subtitleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 118f), new Vector2(1000f, 36f));

            Vector2 buttonSize = new Vector2(420f, 86f);
            startButton = UiFactory.CreateButton(
                "StartButton",
                canvas.transform,
                string.Empty,
                36,
                buttonSize,
                new Color(0.16f, 0.42f, 0.25f, 0.96f),
                Color.white,
                out startLabel);
            UiFactory.Place((RectTransform)startButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), buttonSize);
            startButton.onClick.AddListener(OnStartClicked);

            quitButton = UiFactory.CreateButton(
                "QuitButton",
                canvas.transform,
                string.Empty,
                36,
                buttonSize,
                new Color(0.30f, 0.18f, 0.18f, 0.96f),
                Color.white,
                out quitLabel);
            UiFactory.Place((RectTransform)quitButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), buttonSize);
            quitButton.onClick.AddListener(OnQuitClicked);
        }

        private void RefreshTexts(HudTextConfigAsset texts)
        {
            cachedTexts = texts;
            cachedRevision = texts != null ? texts.Revision : 0;
            if (texts == null)
            {
                return;
            }

            if (titleText != null)
            {
                titleText.text = texts.MenuTitle;
            }

            if (startLabel != null)
            {
                startLabel.text = texts.MenuStartButton;
            }

            if (quitLabel != null)
            {
                quitLabel.text = texts.MenuQuitButton;
            }
        }

        private void OnStartClicked()
        {
            if (loading)
            {
                return;
            }

            loading = true;
            SceneManager.LoadScene(UiSceneNames.Combat);
        }

        private void OnQuitClicked()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
