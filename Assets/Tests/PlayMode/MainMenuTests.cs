namespace ZombieDoomsday.PlayModeTests
{
    using System.Collections;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;
    using UnityEngine.UI;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Session;

    public sealed class MainMenuTests
    {
        [UnityTest]
        public IEnumerator Menu_StartPauseReturnAndStartAgain()
        {
            Assert.AreEqual("Assets/Scenes/MainMenu.unity", SceneUtility.GetScenePathByBuildIndex(0));
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.IsNull(CompositionRoot.Instance);
            Assert.AreEqual("play", EventSystem.current.currentSelectedGameObject.name);

            var input = EventSystem.current;
            var down = new AxisEventData(input) { moveDir = MoveDirection.Down, moveVector = Vector2.down };
            ExecuteEvents.Execute(input.currentSelectedGameObject, down, ExecuteEvents.moveHandler);
            Assert.AreEqual("controls", input.currentSelectedGameObject.name);
            ExecuteEvents.Execute(input.currentSelectedGameObject, new BaseEventData(input), ExecuteEvents.submitHandler);
            Click("closeGuide");
            Assert.AreEqual("controls", input.currentSelectedGameObject.name);
            Click("settings");
            var volume = GameObject.Find("Volume").GetComponent<Slider>();
            Assert.AreEqual(volume.gameObject, input.currentSelectedGameObject);
            Assert.AreEqual(0, volume.minValue);
            Assert.AreEqual(100, volume.maxValue);
            Click("closeOptions");
            Click("exit");
            Assert.AreEqual("cancel", EventSystem.current.currentSelectedGameObject.name);
            Click("cancel");

            for (int i = 0; i < 2; i++)
            {
                var play = GameObject.Find("play");
                Click("play");
                Assert.IsFalse(play.activeInHierarchy, "Do not accept a second click while loading");
                yield return WaitForScene("Combat");
                var session = CompositionRoot.Instance.Session;
                var director = CombatDirector.Instance;
                Assert.AreEqual(SessionPhase.Running, session.CurrentPhase);
                Assert.AreEqual(1, director.RoundNumber);
                Assert.IsTrue(director.CanStartNextRound);
                Assert.IsNotEmpty(director.CurrentWeaponId);
                Assert.Greater(director.AmmoInMagazine, 0);
                Assert.AreEqual(director.PlayerMaxHealth, director.PlayerHealth);
                Assert.AreEqual(0, director.Score);
                Assert.IsTrue(director.RequestStartNextRound());
                yield return null;

                Assert.AreEqual(SessionCommandResult.Executed, session.PauseSession());
                yield return null;
                Assert.AreEqual(0f, Time.timeScale);
                if (i == 1)
                {
                    Click("resume");
                    yield return null;
                    Assert.AreEqual(SessionPhase.Running, session.CurrentPhase);
                    Assert.AreEqual(SessionCommandResult.Executed, session.EndSession("death"));
                    yield return null;
                    Assert.IsNull(GameObject.Find("resume"));
                    Click("restart");
                    yield return null;
                    Assert.IsTrue(director.CanStartNextRound);
                    Assert.AreEqual(SessionCommandResult.Executed, session.EndSession("death"));
                    yield return null;
                }

                Click("back");
                yield return WaitForScene("MainMenu");
                Assert.IsNull(CompositionRoot.Instance);
                Assert.IsNull(CombatDirector.Instance);
                Assert.AreEqual(1f, Time.timeScale);
            }
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name);
            Assert.IsNotNull(button, name);
            var click = new PointerEventData(EventSystem.current);
            Assert.IsTrue(ExecuteEvents.Execute(button, click, ExecuteEvents.pointerClickHandler), name);
        }

        private static IEnumerator WaitForScene(string name)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
            yield return null;
        }
    }
}
