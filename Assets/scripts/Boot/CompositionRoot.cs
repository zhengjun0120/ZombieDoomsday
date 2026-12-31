// @trace DR-26 DR-27 DR-28 SYS-01
namespace ZombieDoomsday.Boot
{
    using UnityEngine;
    using ZombieDoomsday.Audio;
    using ZombieDoomsday.Config;
    using ZombieDoomsday.Core.Clock;
    using ZombieDoomsday.Core.Diagnostics;
    using ZombieDoomsday.Core.Events;
    using ZombieDoomsday.DebugUI;
    using ZombieDoomsday.Input;
    using ZombieDoomsday.Session;

    /// <summary>
    /// Single composition root: creates clock, bus, input, session and debug HUD in a
    /// fixed order and drives the frame update. Systems are released in reverse order.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class CompositionRoot : MonoBehaviour
    {
        public static CompositionRoot Instance { get; private set; }

        [SerializeField] private SessionConfigAsset sessionConfig;
        [SerializeField] private InputConfigAsset inputConfig;
        [SerializeField] private Camera mainCamera;
        [SerializeField] private DebugHudView debugHud;
        [SerializeField] private AudioClip fightBgm;
        [SerializeField] private AudioClip breakBgm;
        [SerializeField] private AudioClip bossBgm;

        private EventBus bus;
        private GameClock clock;
        private LegacyInputSource input;
        private GameSession session;
        private AudioService audio;
        private BgmService bgm;

        public GameSession Session => session;
        public IGameClock Clock => clock;
        public IEventBus Bus => bus;

        /// <summary>Input snapshot sampled this frame (phase-gated). Combat systems read this instead of engine input.</summary>
        public InputSnapshot CurrentInput { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                GameLog.Warning(GameLog.Session, "duplicate CompositionRoot detected, destroying " + name);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Initialize();
        }

        private void Initialize()
        {
            bus = new EventBus();
            clock = new GameClock(new UnityTimeSource());

            if (mainCamera == null)
            {
                // One-time lookup at assembly time is allowed by RL-03.
                mainCamera = Camera.main;
            }

            ValidateConfigs();

            input = new LegacyInputSource(inputConfig, mainCamera, IsPointerOverUi);
            session = new GameSession(bus, clock, sessionConfig);
            audio = new AudioService(bus, gameObject);
            bgm = new BgmService(bus, gameObject, fightBgm, breakBgm, bossBgm);

            if (debugHud != null)
            {
                debugHud.Bind(bus, session, clock);
            }

            session.StartSession();
        }

        private void Start()
        {
            MasterVolume.Initialize();
        }

        private void Update()
        {
            if (session == null)
            {
                return;
            }

            // Frame order (deviation from manual 3.7, recorded in the implementation log):
            // the frame guard must reset BEFORE input handling, otherwise transitions made
            // during Awake (auto-start) would refuse the first pause as a same-frame duplicate.
            session.Tick();
            input.SetPhaseGate(session.CurrentPhase);
            var snapshot = input.Sample();
            CurrentInput = snapshot;
            if (snapshot.PausePressed)
            {
                session.TogglePause();
            }

            // Test convenience entry (manual 3.8): Ctrl+R restarts the session.
            if (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.R))
            {
                session.RestartSession();
            }

            clock.Tick();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (session == null)
            {
                return;
            }

            GameLog.Info(GameLog.Cleanup, "composition root releasing systems in reverse order");
            session.Shutdown("exit");
            audio?.Dispose();
            audio = null;
            bgm?.Dispose();
            bgm = null;
            bus.Dispose();
            clock.SetRunning(true);
            GameLog.Info(GameLog.Cleanup, "composition root disposed");
        }

        private void ValidateConfigs()
        {
            if (sessionConfig == null || inputConfig == null)
            {
                GameLog.Error(GameLog.Config, "configs not wired on CompositionRoot; run menu ZombieDoomsday/Bootstrap/Generate Scene And Configs");
                return;
            }

            ConfigCatalog.Load(new RuntimeConfigAsset[] { sessionConfig, inputConfig });
        }

        private static bool IsPointerOverUi()
        {
            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            return eventSystem != null && eventSystem.IsPointerOverGameObject();
        }
    }
}
