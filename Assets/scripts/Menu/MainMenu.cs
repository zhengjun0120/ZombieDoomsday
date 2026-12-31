namespace ZombieDoomsday.Menu
{
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.SceneManagement;
    using UnityEngine.UI;
    using ZombieDoomsday.Audio;

    public sealed class MainMenu : MonoBehaviour
    {
        private const string FullscreenKey = "Menu.Fullscreen";

        [Header("Home")]
        [SerializeField] private GameObject home;
        [SerializeField] private Button play;
        [SerializeField] private Button controls;
        [SerializeField] private Button settings;
        [SerializeField] private Button exit;
        [SerializeField] private Text status;

        [Header("Controls")]
        [SerializeField] private GameObject guide;
        [SerializeField] private Button closeGuide;

        [Header("Settings")]
        [SerializeField] private GameObject options;
        [SerializeField] private Slider volume;
        [SerializeField] private Text volumeValue;
        [SerializeField] private Button display;
        [SerializeField] private Text displayValue;
        [SerializeField] private Button closeOptions;

        [Header("Quit")]
        [SerializeField] private GameObject confirmation;
        [SerializeField] private Button confirm;
        [SerializeField] private Button cancel;

        private bool fullscreen;
        private bool loading;
        private Selectable focus;
        private Button returnTo;

        private void Start()
        {
            fullscreen = PlayerPrefs.GetInt(FullscreenKey, 1) != 0;
            ApplyDisplay();
            volume.SetValueWithoutNotify(MasterVolume.Percent);
            volumeValue.text = MasterVolume.Percent + "%";
            MasterVolume.Initialize();

            play.onClick.AddListener(Play);
            controls.onClick.AddListener(() => Show(guide, closeGuide, controls));
            settings.onClick.AddListener(() => Show(options, volume, settings));
            exit.onClick.AddListener(() => Show(confirmation, cancel, exit));
            closeGuide.onClick.AddListener(Back);
            closeOptions.onClick.AddListener(Back);
            cancel.onClick.AddListener(Back);
            confirm.onClick.AddListener(Quit);
            display.onClick.AddListener(ToggleDisplay);
            volume.onValueChanged.AddListener(SetVolume);
            Show(home, play);
        }

        private void LateUpdate()
        {
            if (loading || EventSystem.current == null) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (home.activeSelf) Show(confirmation, cancel, exit);
                else Back();
                return;
            }

            // Clicking the scenery clears the EventSystem selection.
            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected == null) focus.Select();
            else if (selected != focus.gameObject && selected.TryGetComponent(out Selectable row)) focus = row;
        }

        private void Show(GameObject page, Selectable first, Button from = null)
        {
            status.text = string.Empty;
            home.SetActive(page == home);
            guide.SetActive(page == guide);
            options.SetActive(page == options);
            confirmation.SetActive(page == confirmation);
            returnTo = from;
            focus = first;
            focus.Select();
        }

        private void Back()
        {
            if (options.activeSelf) PlayerPrefs.Save();
            Show(home, returnTo);
        }

        private void Play()
        {
            if (loading) return;
            if (!Application.CanStreamedLevelBeLoaded("Combat"))
            {
                status.text = "无法加载战斗场景，请检查构建设置";
                return;
            }

            loading = true;
            home.SetActive(false);
            status.rectTransform.anchoredPosition = new Vector2(0, -87);
            status.text = "正在进入门厅…";
            SceneManager.LoadSceneAsync("Combat", LoadSceneMode.Single);
        }

        private void SetVolume(float value)
        {
            MasterVolume.Percent = Mathf.RoundToInt(value);
            volumeValue.text = MasterVolume.Percent + "%";
        }

        private void ToggleDisplay()
        {
            fullscreen = !fullscreen;
            PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
            ApplyDisplay();
        }

        private void ApplyDisplay()
        {
            displayValue.text = fullscreen ? "显示模式     全屏" : "显示模式     窗口";
            if (Application.isEditor || Screen.fullScreen == fullscreen) return;
            if (fullscreen)
            {
                var resolution = Screen.currentResolution;
                Screen.SetResolution(resolution.width, resolution.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
