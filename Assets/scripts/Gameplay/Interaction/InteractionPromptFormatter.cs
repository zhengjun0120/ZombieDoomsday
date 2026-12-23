// @trace DR-89 DR-91 FR-08-01 FR-08-05 FR-13-03 FR-13-05 SYS-13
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
                default:
                    return string.Empty;
            }
        }
    }
}
