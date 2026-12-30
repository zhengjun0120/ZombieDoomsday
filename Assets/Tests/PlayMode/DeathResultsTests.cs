// @trace FR-13-07 FR-10-07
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
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Zombies;
    using ZombieDoomsday.Session;

    public sealed class DeathResultsTests
    {
        [UnityTest]
        public IEnumerator Results_CountEachKillOnce_PreserveSpentScore_AndResetOnRestart()
        {
            yield return SceneManager.LoadSceneAsync("Combat");
            yield return null;
            var run = CombatDirector.Instance;
            var session = CompositionRoot.Instance.Session;
            Assert.IsTrue(run.RequestStartNextRound());
            yield return WaitForEnemy(run);

            var first = run.ActiveZombies[0];
            first.ApplyHit(9999f);
            first.ApplyHit(9999f);
            Assert.AreEqual(1, run.Kills);
            int score = run.Score;
            Assert.Greater(score, 0);
            Assert.IsTrue(run.DebugSetGold(5000));
            var shop = GameObject.Find("WeaponBuyPoint").GetComponent<WeaponPurchasePointView>();
            Assert.IsTrue(shop.Interact("results-buy").IsSuccess);
            Assert.Less(run.Gold, 5000);

            session.PauseSession();
            yield return null;
            Assert.IsNull(GameObject.Find("Results"));
            session.ResumeSession();
            yield return WaitForEnemy(run);
            ((IZombieAttackHost)run.ActiveZombies[0]).DealMeleeDamage(9999f);
            yield return null;
            Assert.AreEqual(SessionPhase.Ended, session.CurrentPhase);
            Assert.IsNull(GameObject.Find("resume"));
            Assert.AreEqual("1", Stat("round"));
            Assert.AreEqual("1", Stat("kills"));
            Assert.AreEqual(score.ToString(), Stat("score"));
            Assert.AreEqual("restart", EventSystem.current.currentSelectedGameObject.name);

            var input = EventSystem.current;
            ExecuteEvents.Execute(input.currentSelectedGameObject, new BaseEventData(input), ExecuteEvents.submitHandler);
            yield return null;
            Assert.AreEqual(SessionPhase.Running, session.CurrentPhase);
            Assert.IsNull(GameObject.Find("Results"));
            Assert.AreEqual(0, run.Kills);
            Assert.AreEqual(0, run.Score);

            Assert.IsTrue(run.RequestStartNextRound());
            yield return WaitForEnemy(run);
            ((IZombieAttackHost)run.ActiveZombies[0]).DealMeleeDamage(9999f);
            yield return null;
            Assert.AreEqual("0", Stat("kills"));
            Assert.AreEqual("0", Stat("score"));
        }

        private static IEnumerator WaitForEnemy(CombatDirector run)
        {
            float deadline = Time.realtimeSinceStartup + 10f;
            while (run.ActiveZombieCount == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.Greater(run.ActiveZombieCount, 0);
        }

        private static string Stat(string id)
        {
            return GameObject.Find("Results/Stats/" + id + "/Value").GetComponent<Text>().text;
        }
    }
}
