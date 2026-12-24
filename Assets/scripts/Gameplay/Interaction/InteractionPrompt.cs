// @trace DR-89 DR-91 DR-124 FR-08-01 FR-08-05 FR-13-03 FR-14-09 SYS-13
namespace ZombieDoomsday.Gameplay.Interaction
{
    public enum InteractionPromptKind
    {
        None = 0,
        WeaponBuy,
        WeaponBuyInsufficientGold,
        WeaponRefill,
        WeaponRefillInsufficientGold,
        WeaponAmmoFull,
        OpenDoor,
        DoorInsufficientGold,
        BoardRepair,
        BoardRepairing,
        BoardFull,
        UpgradeAvailable,
        UpgradeInsufficientGold,
        UpgradeAlreadyUpgraded,
        DrinkBuy,
        DrinkBuyInsufficientGold,
        DrinkLimitReached,
        MysteryBoxOpen,
        MysteryBoxInsufficientGold,
        MysteryBoxBusy
    }

    /// <summary>
    /// Structured interaction prompt (pure data). Label reuses the offer's display string so
    /// building prompts every frame allocates nothing; the HUD formats text only on change.
    /// Count/MaxCount carry board counts for hatch prompts and stay 0 for other kinds.
    /// </summary>
    public readonly struct InteractionPrompt
    {
        public readonly InteractionPromptKind Kind;
        public readonly string Label;
        public readonly int Cost;
        public readonly int Count;
        public readonly int MaxCount;

        public InteractionPrompt(InteractionPromptKind kind, string label, int cost)
            : this(kind, label, cost, 0, 0)
        {
        }

        public InteractionPrompt(InteractionPromptKind kind, string label, int cost, int count, int maxCount)
        {
            Kind = kind;
            Label = label ?? string.Empty;
            Cost = cost;
            Count = count;
            MaxCount = maxCount;
        }
    }
}
