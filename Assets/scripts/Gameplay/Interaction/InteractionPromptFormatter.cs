// @trace DR-89 DR-91 DR-124 FR-08-01 FR-08-05 FR-13-03 FR-13-05 FR-14-09 SYS-13
namespace ZombieDoomsday.Gameplay.Interaction
{
    /// <summary>Maps structured prompts to display text (ASCII to match the existing HUD).</summary>
    public static class InteractionPromptFormatter
    {
        public static string Format(in InteractionPrompt prompt)
        {
            switch (prompt.Kind)
            {
                case InteractionPromptKind.WeaponBuy:
                    return "[E] Buy " + prompt.Label + " (" + prompt.Cost + " gold)";
                case InteractionPromptKind.WeaponBuyInsufficientGold:
                    return "Need " + prompt.Cost + " gold for " + prompt.Label;
                case InteractionPromptKind.WeaponRefill:
                    return "[E] Refill ammo (" + prompt.Cost + " gold)";
                case InteractionPromptKind.WeaponRefillInsufficientGold:
                    return "Need " + prompt.Cost + " gold to refill";
                case InteractionPromptKind.WeaponAmmoFull:
                    return "Ammo full";
                case InteractionPromptKind.OpenDoor:
                    return "[E] Open door - " + prompt.Label + " (" + prompt.Cost + " gold)";
                case InteractionPromptKind.DoorInsufficientGold:
                    return "Need " + prompt.Cost + " gold for " + prompt.Label;
                case InteractionPromptKind.BoardRepair:
                    return "[Hold E] Repair boards (" + prompt.Count + "/" + prompt.MaxCount + ")";
                case InteractionPromptKind.BoardRepairing:
                    return "Repairing... (" + prompt.Count + "/" + prompt.MaxCount + ")";
                case InteractionPromptKind.BoardFull:
                    return "Boards full";
                case InteractionPromptKind.UpgradeAvailable:
                    return "[E] Upgrade weapon (" + prompt.Cost + " gold)";
                case InteractionPromptKind.UpgradeInsufficientGold:
                    return "Need " + prompt.Cost + " gold to upgrade";
                case InteractionPromptKind.UpgradeAlreadyUpgraded:
                    return "Weapon already upgraded";
                case InteractionPromptKind.DrinkBuy:
                    return "[E] Buy " + prompt.Label + " (" + prompt.Cost + " gold)" + FormatPurchaseCount(prompt);
                case InteractionPromptKind.DrinkBuyInsufficientGold:
                    return "Need " + prompt.Cost + " gold for " + prompt.Label + FormatPurchaseCount(prompt);
                case InteractionPromptKind.DrinkLimitReached:
                    return "Limit reached: " + prompt.Label + FormatPurchaseCount(prompt);
                case InteractionPromptKind.MysteryBoxOpen:
                    return "[E] Open mystery box (" + prompt.Cost + " gold)";
                case InteractionPromptKind.MysteryBoxInsufficientGold:
                    return "Need " + prompt.Cost + " gold for mystery box";
                case InteractionPromptKind.MysteryBoxBusy:
                    return "Opening mystery box...";
                default:
                    return string.Empty;
            }
        }

        private static string FormatPurchaseCount(in InteractionPrompt prompt)
        {
            return prompt.MaxCount > 0 ? " [" + prompt.Count + "/" + prompt.MaxCount + "]" : string.Empty;
        }
    }
}
