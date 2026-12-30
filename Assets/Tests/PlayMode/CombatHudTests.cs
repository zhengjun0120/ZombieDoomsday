namespace ZombieDoomsday.PlayModeTests
{
    using System.Collections;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;
    using UnityEngine.UI;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Interaction;

    public sealed class CombatHudTests
    {
        [UnityTest]
        public IEnumerator Hud_TracksInventoryRoundPauseAndRestart_WithoutBlockingAim()
        {
            yield return SceneManager.LoadSceneAsync("Combat");
            yield return null;
            var hud = Object.FindObjectOfType<CombatHudView>();
            var director = CombatDirector.Instance;
            var session = CompositionRoot.Instance.Session;
            var canvas = hud.GetComponent<Canvas>();
            var dayPrompt = hud.transform.Find("NextRound").gameObject;
            var weapon = hud.transform.Find("Weapon/WeaponIcon").GetComponent<Image>();
            var initial = weapon.sprite;
            var swap = hud.transform.Find("SwitchWeapon").gameObject;
            var health = hud.transform.Find("Vitals/Health/HealthFill").GetComponent<Image>();
            Assert.IsNull(hud.GetComponent<GraphicRaycaster>());
            foreach (var graphic in hud.GetComponentsInChildren<Graphic>(true))
            {
                Assert.IsFalse(graphic.raycastTarget, graphic.name);
            }

            Assert.IsTrue(dayPrompt.activeInHierarchy);
            Assert.AreEqual(1f, health.fillAmount);
            Assert.IsNotNull(initial);
            Assert.IsFalse(swap.activeSelf);
            Assert.IsTrue(director.DebugSetGold(5000));
            var shop = GameObject.Find("WeaponBuyPoint").GetComponent<WeaponPurchasePointView>();
            Assert.IsTrue(shop.Interact("hud-buy").IsSuccess);
            var machine = Object.FindObjectOfType<DrinkMachineView>();
            Assert.IsTrue(machine.Interact("hud-drink").IsSuccess);
            Assert.IsTrue(director.RequestStartNextRound());
            yield return null;

            Assert.IsFalse(dayPrompt.activeSelf);
            Assert.IsTrue(swap.activeSelf);
            Assert.IsNotNull(weapon.sprite);
            Assert.AreNotEqual(initial, weapon.sprite);
            Assert.AreEqual(1, hud.transform.Find("Drinks").GetComponentsInChildren<Text>().Length);
            StringAssert.Contains(director.Gold.ToString(), hud.transform.Find("Rewards/GoldText").GetComponent<Text>().text);
            Assert.Greater(director.RemainingEnemies, 0);

            session.PauseSession();
            yield return null;
            Assert.IsFalse(canvas.enabled);
            Assert.IsFalse(hud.transform.Find("Crosshair").gameObject.activeSelf);
            session.RestartSession();
            yield return null;
            Assert.IsTrue(canvas.enabled);
            Assert.IsTrue(dayPrompt.activeSelf);
            Assert.IsFalse(swap.activeSelf);
            Assert.AreEqual(initial, weapon.sprite);
            Assert.AreEqual(0, hud.transform.Find("Drinks").GetComponentsInChildren<Text>().Length);
        }
    }
}
