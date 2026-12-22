// @trace DR-01 DR-02 DR-03 DR-05 DR-26 AC-B1-01 AC-B1-02 AC-B1-03 AC-B1-04
namespace ZombieDoomsday.PlayModeTests
{
    using System.Collections;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Session;

    public sealed class SessionLifecycleTests
    {
        private const string SceneName = "Bootstrap";

        private static bool BootstrapSceneInBuildSettings()
        {
#if UNITY_EDITOR
            foreach (var scene in UnityEditor.EditorBuildSettings.scenes)
            {
                if (scene.path != null && scene.path.EndsWith("Bootstrap.unity"))
                {
                    return true;
                }
            }

            return false;
#else
            return false;
#endif
        }

        [UnityTest]
        public IEnumerator FullLifecycle_StartPauseResumeRestart()
        {
            if (!BootstrapSceneInBuildSettings())
            {
                Assert.Ignore("Bootstrap scene not generated yet; run menu ZombieDoomsday/Bootstrap/Generate Scene And Configs first");
            }

            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);

            var root = CompositionRoot.Instance;
            Assert.IsNotNull(root, "composition root must exist in the Bootstrap scene");

            // AC-B1-01: auto start.
            Assert.AreEqual(SessionPhase.Running, root.Session.CurrentPhase);
            Assert.AreEqual(1f, Time.timeScale, 0.0001f);
            yield return null;
            var timeBeforePause = root.Clock.SessionTime;
            Assert.Greater(timeBeforePause, 0f, "session time must advance while running");

            // AC-B1-02: pause freezes the game clock and the time scale.
            Assert.AreEqual(SessionCommandResult.Executed, root.Session.TogglePause());
            Assert.AreEqual(SessionPhase.Paused, root.Session.CurrentPhase);
            Assert.AreEqual(0f, Time.timeScale, 0.0001f);
            yield return null;
            yield return null;
            Assert.AreEqual(timeBeforePause, root.Clock.SessionTime, 0.0001f, "session time must freeze while paused");

            // AC-B1-03: resume restores running.
            Assert.AreEqual(SessionCommandResult.Executed, root.Session.TogglePause());
            Assert.AreEqual(SessionPhase.Running, root.Session.CurrentPhase);
            Assert.AreEqual(1f, Time.timeScale, 0.0001f);
            yield return null;
            Assert.GreaterOrEqual(root.Clock.SessionTime, timeBeforePause);

            // AC-B1-04: restart cleans up and starts fresh.
            Assert.AreEqual(SessionCommandResult.Executed, root.Session.RestartSession());
            Assert.AreEqual(SessionPhase.Running, root.Session.CurrentPhase);
            Assert.LessOrEqual(root.Clock.SessionTime, 1f / 120f, "session time must be reset by restart");
            Assert.AreEqual(1f, Time.timeScale, 0.0001f);
        }

        [UnityTest]
        public IEnumerator DuplicateToggleInSameFrame_OnlySwitchesOnce()
        {
            if (!BootstrapSceneInBuildSettings())
            {
                Assert.Ignore("Bootstrap scene not generated yet; run menu ZombieDoomsday/Bootstrap/Generate Scene And Configs first");
            }

            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null; // let the composition root run one Update so the frame guard opens

            var root = CompositionRoot.Instance;
            Assert.IsNotNull(root);
            Assert.AreEqual(SessionPhase.Running, root.Session.CurrentPhase);

            Assert.AreEqual(SessionCommandResult.Executed, root.Session.TogglePause());
            Assert.AreEqual(SessionCommandResult.RefusedDuplicate, root.Session.TogglePause());
            Assert.AreEqual(SessionPhase.Paused, root.Session.CurrentPhase);

            // Restore running state for whatever runs next.
            yield return null;
            root.Session.TogglePause();
        }
    }
}
