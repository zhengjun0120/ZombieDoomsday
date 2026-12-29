namespace ZombieDoomsday.Menu
{
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.SceneManagement;
    using UnityEngine.UI;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Core.Events;
    using ZombieDoomsday.Session;

    public sealed class SessionMenu : MonoBehaviour
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private Text title;
        [SerializeField] private Button resume;
        [SerializeField] private Button restart;
        [SerializeField] private Button back;

        private EventSubscription subscription;
        private bool leaving;

        private void Start()
        {
            var root = CompositionRoot.Instance;
            resume.onClick.AddListener(() => root.Session.ResumeSession());
            restart.onClick.AddListener(() => root.Session.RestartSession());
            back.onClick.AddListener(ReturnToMenu);
            subscription = root.Bus.Subscribe<SessionPhaseChanged>(e => Refresh(e.To));
            Refresh(root.Session.CurrentPhase);
        }

        private void Refresh(SessionPhase phase)
        {
            if (leaving || !overlay) return;
            bool paused = phase == SessionPhase.Paused;
            overlay.SetActive(paused || phase == SessionPhase.Ended);
            if (!overlay.activeSelf) return;

            title.text = paused ? "游戏暂停" : "生存结束";
            resume.gameObject.SetActive(paused);
            (paused ? resume : restart).Select();
        }

        private void LateUpdate()
        {
            if (overlay.activeSelf && EventSystem.current != null && !EventSystem.current.currentSelectedGameObject)
            {
                (resume.gameObject.activeSelf ? resume : restart).Select();
            }
        }

        private void ReturnToMenu()
        {
            if (leaving) return;
            leaving = true;
            overlay.SetActive(false);
            SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            subscription?.Dispose();
        }
    }
}
