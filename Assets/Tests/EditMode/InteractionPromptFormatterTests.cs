// @trace DR-89 DR-91 FR-08-01 FR-08-05 FR-13-05 SYS-13
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Interaction;

    public sealed class InteractionPromptFormatterTests
    {
        [Test]
        public void None_FormatsToEmpty()
        {
            Assert.AreEqual(string.Empty, InteractionPromptFormatter.Format(default));
        }

        [Test]
        public void WeaponBuy_ShowsInteractKeyLabelAndPrice()
        {
            var prompt = new InteractionPrompt(InteractionPromptKind.WeaponBuy, "Rifle", 500);
            Assert.AreEqual("[E] Buy Rifle (500 gold)", InteractionPromptFormatter.Format(prompt));
        }

        [Test]
        public void WeaponBuyInsufficientGold_ShowsNeedPrice()
        {
            var prompt = new InteractionPrompt(InteractionPromptKind.WeaponBuyInsufficientGold, "Rifle", 500);
            Assert.AreEqual("Need 500 gold for Rifle", InteractionPromptFormatter.Format(prompt));
        }

        [Test]
        public void WeaponRefill_ShowsRefillPrice()
        {
            var prompt = new InteractionPrompt(InteractionPromptKind.WeaponRefill, "Rifle", 100);
            Assert.AreEqual("[E] Refill ammo (100 gold)", InteractionPromptFormatter.Format(prompt));
        }

        [Test]
        public void WeaponRefillInsufficientGold_ShowsNeedPrice()
        {
            var prompt = new InteractionPrompt(InteractionPromptKind.WeaponRefillInsufficientGold, "Rifle", 100);
            Assert.AreEqual("Need 100 gold to refill", InteractionPromptFormatter.Format(prompt));
        }

        [Test]
        public void WeaponAmmoFull_ShowsAmmoFull()
        {
            var prompt = new InteractionPrompt(InteractionPromptKind.WeaponAmmoFull, "Rifle", 0);
            Assert.AreEqual("Ammo full", InteractionPromptFormatter.Format(prompt));
        }
    }
}
