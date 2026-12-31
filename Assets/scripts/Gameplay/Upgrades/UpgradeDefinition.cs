// @trace DR-138 DR-139 FR-09-01 FR-09-02 SYS-09
namespace ZombieDoomsday.Gameplay.Upgrades
{
    using System;
    using ZombieDoomsday.Gameplay.Stats;

    /// <summary>One upgrade level: its gold price and the stat modifiers applied when bought.</summary>
    public readonly struct UpgradeStepDefinition
    {
        public readonly int Price;
        public readonly StatModifier[] Modifiers;

        public UpgradeStepDefinition(int price, StatModifier[] modifiers)
        {
            Price = price < 0 ? 0 : price;
            if (modifiers == null || modifiers.Length == 0)
            {
                Modifiers = new StatModifier[0];
                return;
            }

            var copy = new StatModifier[modifiers.Length];
            for (int i = 0; i < modifiers.Length; i++)
            {
                copy[i] = modifiers[i];
            }

            Modifiers = copy;
        }

        /// <summary>Convenience ctor: a level that changes exactly one stat.</summary>
        public UpgradeStepDefinition(int price, StatId stat, ModifierOp op, float value)
            : this(price, new[] { new StatModifier(stat, op, value) })
        {
        }

        /// <summary>False when the level configures no modifiers (treated as not upgradable).</summary>
        public bool IsValid => Modifiers != null && Modifiers.Length > 0;

        public StatModifier[] ToModifiers()
        {
            var copy = new StatModifier[Modifiers.Length];
            for (int i = 0; i < Modifiers.Length; i++)
            {
                copy[i] = Modifiers[i];
            }

            return copy;
        }
    }

    /// <summary>Ordered upgrade levels bound to one weapon id.</summary>
    public readonly struct UpgradeTrackDefinition
    {
        public readonly string WeaponId;
        public readonly UpgradeStepDefinition[] Steps;

        public UpgradeTrackDefinition(string weaponId, UpgradeStepDefinition[] steps)
        {
            WeaponId = weaponId ?? string.Empty;
            Steps = steps ?? new UpgradeStepDefinition[0];
        }
    }

    /// <summary>
    /// Upgrade station configuration (pure data): a shared display label, one default upgrade
    /// track (used by weapons without their own track) and per-weapon tracks matched by the
    /// weapon's stable WeaponId. Each track is an ordered list of levels; every level carries
    /// its own gold price and can change one or several stats at once.
    /// </summary>
    public readonly struct UpgradeDefinition
    {
        public readonly string Label;
        public readonly UpgradeStepDefinition[] DefaultSteps;
        public readonly UpgradeTrackDefinition[] WeaponTracks;

        public UpgradeDefinition(string label, UpgradeStepDefinition[] defaultSteps, UpgradeTrackDefinition[] weaponTracks = null)
        {
            Label = label ?? string.Empty;
            DefaultSteps = defaultSteps ?? new UpgradeStepDefinition[0];
            WeaponTracks = weaponTracks ?? new UpgradeTrackDefinition[0];
        }

        /// <summary>Legacy single-level definition: one default price + one modifier, one level only.</summary>
        public UpgradeDefinition(string label, int price, StatId stat, ModifierOp op, float value)
            : this(label, new[] { new UpgradeStepDefinition(price, stat, op, value) }, null)
        {
        }

        /// <summary>First level of the default track (legacy single-upgrade readers).</summary>
        public int Price => DefaultSteps.Length > 0 ? DefaultSteps[0].Price : 0;

        public StatId Stat => FirstDefaultModifier().Stat;
        public ModifierOp Op => FirstDefaultModifier().Op;
        public float Value => FirstDefaultModifier().Value;

        /// <summary>Modifiers of the first default level (legacy single-upgrade reader).</summary>
        public StatModifier[] ToModifiers()
        {
            for (int i = 0; i < DefaultSteps.Length; i++)
            {
                if (DefaultSteps[i].IsValid)
                {
                    return DefaultSteps[i].ToModifiers();
                }
            }

            return new StatModifier[0];
        }

        /// <summary>
        /// Ordered levels for a weapon: its own track when one matches the weapon id
        /// (case-sensitive, exact), otherwise the default track. Empty when the weapon
        /// cannot be upgraded; a matched track with zero levels explicitly disables upgrades.
        /// </summary>
        public UpgradeStepDefinition[] StepsFor(string weaponId)
        {
            if (!string.IsNullOrEmpty(weaponId))
            {
                for (int i = 0; i < WeaponTracks.Length; i++)
                {
                    if (WeaponTracks[i].Steps != null && string.Equals(WeaponTracks[i].WeaponId, weaponId, StringComparison.Ordinal))
                    {
                        return WeaponTracks[i].Steps;
                    }
                }
            }

            return DefaultSteps ?? new UpgradeStepDefinition[0];
        }

        /// <summary>Total configured levels for the weapon (0 = not upgradable).</summary>
        public int MaxTier(string weaponId)
        {
            UpgradeStepDefinition[] steps = StepsFor(weaponId);
            return steps != null ? steps.Length : 0;
        }

        /// <summary>Zero-based level lookup for the weapon; false when out of range or the level has no modifiers.</summary>
        public bool TryGetStep(string weaponId, int tier, out UpgradeStepDefinition step)
        {
            UpgradeStepDefinition[] steps = StepsFor(weaponId);
            if (steps != null && tier >= 0 && tier < steps.Length && steps[tier].IsValid)
            {
                step = steps[tier];
                return true;
            }

            step = default(UpgradeStepDefinition);
            return false;
        }

        private StatModifier FirstDefaultModifier()
        {
            for (int i = 0; i < DefaultSteps.Length; i++)
            {
                if (DefaultSteps[i].IsValid)
                {
                    return DefaultSteps[i].Modifiers[0];
                }
            }

            return default(StatModifier);
        }
    }
}
