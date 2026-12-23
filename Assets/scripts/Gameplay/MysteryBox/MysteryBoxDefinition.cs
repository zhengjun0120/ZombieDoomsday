// @trace DR-159 DR-160 DR-162 DR-163 DR-164 DR-165 FR-11-01 FR-11-02 FR-11-04 FR-11-05 SYS-11
namespace ZombieDoomsday.Gameplay.MysteryBox
{
    using ZombieDoomsday.Gameplay.Stats;
    using ZombieDoomsday.Gameplay.Weapons;

    public enum MysteryBoxState
    {
        Idle,
        Spinning
    }

    public enum MysteryBoxOfferState
    {
        None,
        OpenAvailable,
        OpenInsufficientGold,
        Busy
    }

    public enum MysteryBoxResultType
    {
        None,
        NewWeapon,
        DuplicateUpgrade
    }

    public readonly struct MysteryBoxResult
    {
        public readonly MysteryBoxResultType Type;
        public readonly string WeaponName;
        public readonly int MysteryStacks;

        public MysteryBoxResult(MysteryBoxResultType type, string weaponName, int mysteryStacks)
        {
            Type = type;
            WeaponName = weaponName ?? string.Empty;
            MysteryStacks = mysteryStacks;
        }
    }

    public readonly struct MysteryBoxDefinition
    {
        public readonly string Label;
        public readonly int Price;
        public readonly float SpinSeconds;
        public readonly float OwnedWeightFactor;
        public readonly WeaponDefinition[] Pool;
        public readonly StatModifier RepeatUpgrade;

        public MysteryBoxDefinition(
            string label,
            int price,
            float spinSeconds,
            float ownedWeightFactor,
            WeaponDefinition[] pool,
            StatModifier repeatUpgrade)
        {
            Label = label ?? string.Empty;
            Price = price < 0 ? 0 : price;
            SpinSeconds = spinSeconds < 0f ? 0f : spinSeconds;
            OwnedWeightFactor = ownedWeightFactor < 0f ? 0f : ownedWeightFactor;
            Pool = pool ?? new WeaponDefinition[0];
            RepeatUpgrade = repeatUpgrade;
        }

        public StatModifier[] RepeatUpgradeModifiers()
        {
            return new[] { RepeatUpgrade };
        }
    }
}
