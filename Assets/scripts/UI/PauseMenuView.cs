// @trace FR-13-07 FR-13-08 SYS-14 (UI system)
namespace ZombieDoomsday.UI
{
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.UI;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Session;

    /// <summary>
    /// In-game pause menu shown whenever the session phase is Paused (Esc toggles pause in
    /// CompositionRoot). Two buttons: Back To Home loads the main menu scene, Restart restarts
    /// the session through GameSession.RestartSession (same entry as Ctrl+R). Built at runtime
    /// under the combat HUD canvas so it renders above the HUD and blocks clicks while open.
    /// Wording comes from CombatDirector.HudText (HudTextConfigAsset) and refreshes live.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PauseMenuView : MonoBehaviour
    {
        private CombatDirector director;
        private CompositionRoot root;
        private RectTransform content;
        private Text titleText;
        private Text homeLabel;
        private Text restartLabel;
        private Text resumeHintText;
        private HudTextConfigAsset cachedTexts;
        private int cachedRevision = -1;
        private int lastVisible = -1;

        public bool IsVisible => content != null && content.gameObject.activeSelf;
        public Button HomeButton { get; private set; }
        public Button RestartButton { get; private set; }

        private void Awake()
        {
            BuildIfNeeded();
        }

        public void Bind(CombatDirector combatDirector, CompositionRoot compositionRoot)
        {
            director = combatDirector;
            root = compositionRoot;
            BuildIfNeeded();
            RefreshTexts(director != null ? director.HudText : HudTextConfigAsset.Default);
        }

        private void BuildIfNeeded()
        {
            if (content != null)
            {
                return;
            }

            UiFactory.Stretch((RectTransform)transform);
            UiFactory.EnsureEventSystem();

            // Full-screen dimmer: raycastTarget blocks clicks from reaching gameplay UI below.
            Image overlay = UiFactory.CreateImage("PauseContent", transform, new Color(0f, 0f, 0f, 0.72f), true);
            content = overlay.rectTransform;
            UiFactory.Stretch(content);

            titleText = UiFactory.CreateText("Title", content, "已暂停", 56, new Color(1f, 0.94f, 0.78f, 1f), TextAnchor.MiddleCenter);
            UiFactory.Place(titleText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(720f, 84f));

            Color homeColor = new Color(0.18f, 0.22f, 0.30f, 0.96f);
            Color restartColor = new Color(0.16f, 0.36f, 0.24f, 0.96f);
            Vector2 buttonSize = new Vector2(380f, 78f);

            HomeButton = UiFactory.CreateButton("HomeButton", content, "回到首页", 32, buttonSize, homeColor, Color.white, out homeLabel);
            UiFactory.Place((RectTransform)HomeButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), buttonSize);
            HomeButton.onClick.AddListener(OnHomeClicked);

            RestartButton = UiFactory.CreateButton("RestartButton", content, "重新开始", 32, buttonSize, restartColor, Color.white, out restartLabel);
            UiFactory.Place((RectTransform)RestartButton.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), buttonSize);
            RestartButton.onClick.AddListener(OnRestartClicked);

            resumeHintText = UiFactory.CreateText("ResumeHint", content, "按 ESC 继续", 22, new Color(1f, 1f, 1f, 0.65f), TextAnchor.MiddleCenter);
            UiFactory.Place(resumeHintText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -160f), new Vector2(720f, 32f));

            content.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (content == null)
            {
                return;
            }

            bool paused = root != null && root.Session != null && root.Session.CurrentPhase == SessionPhase.Paused;
            int visible = paused ? 1 : 0;
            if (visible != lastVisible)
            {
                lastVisible = visible;
                content.gameObject.SetActive(paused);
                if (paused)
                {
                    content.SetAsLastSibling();
                }
            }

            HudTextConfigAsset texts = director != null ? director.HudText : HudTextConfigAsset.Default;
            if (texts != cachedTexts || texts.Revision != cachedRevision)
            {
                RefreshTexts(texts);
            }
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
                titleText.text = texts.PauseTitle;
            }

            if (homeLabel != null)
            {
                homeLabel.text = texts.PauseHomeButton;
            }

            if (restartLabel != null)
            {
                restartLabel.text = texts.PauseRestartButton;
            }

            if (resumeHintText != null)
            {
                resumeHintText.text = texts.PauseResumeHint;
            }
        }

        private void OnHomeClicked()
        {
            SceneManager.LoadScene(UiSceneNames.MainMenu);
        }

        private void OnRestartClicked()
        {
            if (root != null && root.Session != null)
            {
                root.Session.RestartSession();
            }
        }
    }
}
