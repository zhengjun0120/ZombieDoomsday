namespace ZombieDoomsday.Menu
{
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.SceneManagement;
    using UnityEngine.UI;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Core.Events;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Session;

    public sealed class SessionMenu : MonoBehaviour
    {
        [Header("Pause")]
        [SerializeField] private GameObject overlay;
        [SerializeField] private Button resume;
        [SerializeField] private Button restart;
        [SerializeField] private Button back;

        [Header("Survival results")]
        [SerializeField] private GameObject results;
        [SerializeField] private Text roundValue;
        [SerializeField] private Text killsValue;
        [SerializeField] private Text scoreValue;
        [SerializeField] private Button resultsRestart;
        [SerializeField] private Button resultsBack;

        private EventSubscription phaseSubscription;
        private EventSubscription endSubscription;
        private bool leaving;

        private void Start()
        {
            var root = CompositionRoot.Instance;
            var session = root != null ? root.Session : null;
            if (session == null || root.Bus == null)
            {
                // Scripts recompiled while Play mode was running (domain reload) can leave the
                // root without a session; skip wiring instead of throwing every frame.
                return;
            }

            resume.onClick.AddListener(() => session.ResumeSession());
            restart.onClick.AddListener(() => session.RestartSession());
            resultsRestart.onClick.AddListener(() => session.RestartSession());
            back.onClick.AddListener(ReturnToMenu);
            resultsBack.onClick.AddListener(ReturnToMenu);
            phaseSubscription = root.Bus.Subscribe<SessionPhaseChanged>(e => ShowPause(e.To));
            endSubscription = root.Bus.Subscribe<SessionEnded>(e => ShowResults(e.Reason));
            ShowPause(session.CurrentPhase);
            if (session.CurrentPhase == SessionPhase.Ended) ShowResults(session.State.LastEndReason);
        }

        private void ShowPause(SessionPhase phase)
        {
            if (leaving) return;
            results.SetActive(false);
            overlay.SetActive(phase == SessionPhase.Paused);
            if (overlay.activeSelf) resume.Select();
        }

        // EndSession also runs during a manual restart and on scene unload.
        private void ShowResults(string reason)
        {
            if (leaving || reason == "restart" || reason == "exit") return;
            var run = CombatDirector.Instance;
            if (run == null) return;

            roundValue.text = run.RoundNumber.ToString();
            killsValue.text = run.Kills.ToString();
            scoreValue.text = run.Score.ToString();
            results.SetActive(true);
            resultsRestart.Select();
        }

        private void LateUpdate()
        {
            var events = EventSystem.current;
            if (leaving || !events || events.currentSelectedGameObject) return;
            if (overlay.activeSelf) resume.Select();
            else if (results.activeSelf) resultsRestart.Select();
        }

        private void ReturnToMenu()
        {
            if (leaving) return;
            leaving = true;
            overlay.SetActive(false);
            results.SetActive(false);
            SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            phaseSubscription?.Dispose();
            endSubscription?.Dispose();
        }
    }
}
