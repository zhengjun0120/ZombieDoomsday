// @trace DR-89 DR-91 FR-08-01 FR-08-05 SYS-13
namespace ZombieDoomsday.Gameplay.Interaction
{
    public enum InteractionPromptKind
    {
        None = 0,
        WeaponBuy,
        WeaponBuyInsufficientGold,
        WeaponRefill,
        WeaponRefillInsufficientGold,
        WeaponAmmoFull
    }

    /// <summary>
    /// Structured interaction prompt (pure data). Label reuses the offer's display string so
    /// building prompts every frame allocates nothing; the HUD formats text only on change.
    /// </summary>
    public readonly struct InteractionPrompt
    {
        public readonly InteractionPromptKind Kind;
        public readonly string Label;
        public readonly int Cost;

        public InteractionPrompt(InteractionPromptKind kind, string label, int cost)
        {
            Kind = kind;
            Label = label ?? string.Empty;
            Cost = cost;
        }
    }
}
