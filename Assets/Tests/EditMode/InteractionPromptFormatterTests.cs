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

        [Test]
        public void OpenDoor_ShowsKeyLabelAndPrice()
        {
            var prompt = new InteractionPrompt(InteractionPromptKind.OpenDoor, "A-B Door", 750);
            Assert.AreEqual("[E] Open door - A-B Door (750 gold)", InteractionPromptFormatter.Format(prompt));
        }

        [Test]
        public void DoorInsufficientGold_ShowsNeedPrice()
        {
            var prompt = new InteractionPrompt(InteractionPromptKind.DoorInsufficientGold, "A-B Door", 750);
            Assert.AreEqual("Need 750 gold for A-B Door", InteractionPromptFormatter.Format(prompt));
        }

        [Test]
        public void BoardRepair_ShowsHoldKeyAndBoardCounts()
        {
            var prompt = new InteractionPrompt(InteractionPromptKind.BoardRepair, string.Empty, 0, 5, 6);
            Assert.AreEqual("[Hold E] Repair boards (5/6)", InteractionPromptFormatter.Format(prompt));
        }

        [Test]
        public void BoardRepairing_ShowsProgressAndBoardCounts()
        {
            var prompt = new InteractionPrompt(InteractionPromptKind.BoardRepairing, string.Empty, 0, 4, 6);
            Assert.AreEqual("Repairing... (4/6)", InteractionPromptFormatter.Format(prompt));
        }

        [Test]
        public void BoardFull_ShowsBoardsFull()
        {
            var prompt = new InteractionPrompt(InteractionPromptKind.BoardFull, string.Empty, 0, 6, 6);
            Assert.AreEqual("Boards full", InteractionPromptFormatter.Format(prompt));
        }
    }
}
