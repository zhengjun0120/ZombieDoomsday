// @trace DR-89 DR-91 DR-124 FR-08-01 FR-08-05 FR-13-03 FR-13-05 FR-14-09 SYS-13
namespace ZombieDoomsday.Gameplay.Interaction
{
    using ZombieDoomsday.Gameplay.Combat;

    /// <summary>
    /// Maps structured prompts to display text. Templates and defaults live in
    /// HudTextConfigAsset; when no config is passed the built-in English defaults are used.
    /// </summary>
    public static class InteractionPromptFormatter
    {
        public static string Format(in InteractionPrompt prompt)
        {
            return Format(prompt, null);
        }

        public static string Format(in InteractionPrompt prompt, HudTextConfigAsset texts)
        {
            HudTextConfigAsset t = texts != null ? texts : HudTextConfigAsset.Default;
            switch (prompt.Kind)
            {
                case InteractionPromptKind.WeaponBuy:
                    return HudTextConfigAsset.Fill(t.PromptWeaponBuy, HudTextConfigAsset.DefaultPromptWeaponBuy, prompt.Label, prompt.Cost);
                case InteractionPromptKind.WeaponBuyInsufficientGold:
                    return HudTextConfigAsset.Fill(t.PromptWeaponBuyInsufficientGold, HudTextConfigAsset.DefaultPromptWeaponBuyInsufficientGold, prompt.Cost, prompt.Label);
                case InteractionPromptKind.WeaponRefill:
                    return HudTextConfigAsset.Fill(t.PromptWeaponRefill, HudTextConfigAsset.DefaultPromptWeaponRefill, prompt.Cost, prompt.Label);
                case InteractionPromptKind.WeaponRefillInsufficientGold:
                    return HudTextConfigAsset.Fill(t.PromptWeaponRefillInsufficientGold, HudTextConfigAsset.DefaultPromptWeaponRefillInsufficientGold, prompt.Cost, prompt.Label);
                case InteractionPromptKind.WeaponAmmoFull:
                    return HudTextConfigAsset.Fill(t.PromptWeaponAmmoFull, HudTextConfigAsset.DefaultPromptWeaponAmmoFull, prompt.Label);
                case InteractionPromptKind.OpenDoor:
                    return HudTextConfigAsset.Fill(t.PromptOpenDoor, HudTextConfigAsset.DefaultPromptOpenDoor, prompt.Label, prompt.Cost);
                case InteractionPromptKind.DoorInsufficientGold:
                    return HudTextConfigAsset.Fill(t.PromptDoorInsufficientGold, HudTextConfigAsset.DefaultPromptDoorInsufficientGold, prompt.Cost, prompt.Label);
                case InteractionPromptKind.BoardRepair:
                    return HudTextConfigAsset.Fill(t.PromptBoardRepair, HudTextConfigAsset.DefaultPromptBoardRepair, prompt.Count, prompt.MaxCount);
                case InteractionPromptKind.BoardRepairing:
                    return HudTextConfigAsset.Fill(t.PromptBoardRepairing, HudTextConfigAsset.DefaultPromptBoardRepairing, prompt.Count, prompt.MaxCount);
                case InteractionPromptKind.BoardFull:
                    return t.PromptBoardFull;
                case InteractionPromptKind.UpgradeAvailable:
                    return HudTextConfigAsset.Fill(t.PromptUpgradeAvailable, HudTextConfigAsset.DefaultPromptUpgradeAvailable, prompt.Cost);
                case InteractionPromptKind.UpgradeInsufficientGold:
                    return HudTextConfigAsset.Fill(t.PromptUpgradeInsufficientGold, HudTextConfigAsset.DefaultPromptUpgradeInsufficientGold, prompt.Cost);
                case InteractionPromptKind.UpgradeAlreadyUpgraded:
                    return t.PromptUpgradeAlreadyUpgraded;
                case InteractionPromptKind.DrinkBuy:
                    return HudTextConfigAsset.Fill(t.PromptDrinkBuy, HudTextConfigAsset.DefaultPromptDrinkBuy, prompt.Label, prompt.Cost) + FormatPurchaseCount(prompt, t);
                case InteractionPromptKind.DrinkBuyInsufficientGold:
                    return HudTextConfigAsset.Fill(t.PromptDrinkBuyInsufficientGold, HudTextConfigAsset.DefaultPromptDrinkBuyInsufficientGold, prompt.Cost, prompt.Label) + FormatPurchaseCount(prompt, t);
                case InteractionPromptKind.DrinkLimitReached:
                    return HudTextConfigAsset.Fill(t.PromptDrinkLimitReached, HudTextConfigAsset.DefaultPromptDrinkLimitReached, prompt.Label) + FormatPurchaseCount(prompt, t);
                case InteractionPromptKind.MysteryBoxOpen:
                    return HudTextConfigAsset.Fill(t.PromptMysteryBoxOpen, HudTextConfigAsset.DefaultPromptMysteryBoxOpen, prompt.Cost);
                case InteractionPromptKind.MysteryBoxInsufficientGold:
                    return HudTextConfigAsset.Fill(t.PromptMysteryBoxInsufficientGold, HudTextConfigAsset.DefaultPromptMysteryBoxInsufficientGold, prompt.Cost);
                case InteractionPromptKind.MysteryBoxBusy:
                    return t.PromptMysteryBoxBusy;
                default:
                    return string.Empty;
            }
        }

        private static string FormatPurchaseCount(in InteractionPrompt prompt, HudTextConfigAsset t)
        {
            if (prompt.MaxCount <= 0)
            {
                return string.Empty;
            }

            return HudTextConfigAsset.Fill(t.PromptPurchaseCount, HudTextConfigAsset.DefaultPromptPurchaseCount, prompt.Count, prompt.MaxCount);
        }
    }
}
