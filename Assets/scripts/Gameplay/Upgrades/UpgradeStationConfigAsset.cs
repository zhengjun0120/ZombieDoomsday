// @trace DR-138 DR-139 FR-09-01 FR-09-02 SYS-09
namespace ZombieDoomsday.Gameplay.Upgrades
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using ZombieDoomsday.Config;
    using ZombieDoomsday.Gameplay.Stats;

    /// <summary>
    /// Upgrade station tuning: one default upgrade sequence plus per-weapon tracks. Each
    /// track targets a weapon by its stable WeaponId and lists its levels in order; every
    /// level has its own gold price and one or more stat modifiers. Weapons without their
    /// own track fall back to the default levels.
    /// </summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Upgrade Station Config", fileName = "UpgradeStationConfig")]
    public sealed class UpgradeStationConfigAsset : RuntimeConfigAsset
    {
        /// <summary>One stat change inside an upgrade level (inspector-editable).</summary>
        [Serializable]
        public sealed class ModifierEntry
        {
            [SerializeField] private StatId stat = StatId.WeaponDamage;
            [SerializeField] private ModifierOp op = ModifierOp.Multiply;
            [SerializeField] private float value = 1.15f;

            public ModifierEntry()
            {
            }

            public ModifierEntry(StatId stat, ModifierOp op, float value)
            {
                this.stat = stat;
                this.op = op;
                this.value = value;
            }

            public StatModifier ToModifier()
            {
                return new StatModifier(stat, op, value);
            }
        }

        /// <summary>One upgrade level: price in gold plus the modifiers applied when bought.</summary>
        [Serializable]
        public sealed class LevelEntry
        {
            [SerializeField] private int price = 400;
            [SerializeField] private ModifierEntry[] modifiers = new ModifierEntry[0];

            public LevelEntry()
            {
            }

            public LevelEntry(int price, params ModifierEntry[] modifiers)
            {
                this.price = price;
                this.modifiers = modifiers ?? new ModifierEntry[0];
            }

            public int Price => price;

            public UpgradeStepDefinition ToDefinition()
            {
                var list = new List<StatModifier>();
                if (modifiers != null)
                {
                    for (int i = 0; i < modifiers.Length; i++)
                    {
                        if (modifiers[i] != null)
                        {
                            list.Add(modifiers[i].ToModifier());
                        }
                    }
                }

                return new UpgradeStepDefinition(price, list.ToArray());
            }
        }

        /// <summary>Ordered upgrade levels for one weapon id.</summary>
        [Serializable]
        public sealed class WeaponTrackEntry
        {
            [SerializeField] private string weaponId = string.Empty;
            [SerializeField] private LevelEntry[] levels = new LevelEntry[0];

            public WeaponTrackEntry()
            {
            }

            public WeaponTrackEntry(string weaponId, params LevelEntry[] levels)
            {
                this.weaponId = weaponId ?? string.Empty;
                this.levels = levels ?? new LevelEntry[0];
            }

            public string WeaponId => weaponId;

            public UpgradeTrackDefinition ToDefinition()
            {
                return new UpgradeTrackDefinition(weaponId, ConvertLevels(levels));
            }
        }

        [SerializeField] private string label = "Upgrade Station";
        [SerializeField] private LevelEntry[] defaultLevels =
        {
            new LevelEntry(400, new ModifierEntry(StatId.WeaponDamage, ModifierOp.Multiply, 1.35f))
        };
        [SerializeField] private WeaponTrackEntry[] weaponTracks = new WeaponTrackEntry[0];

        /// <summary>Replaces the tuning data programmatically (editor builder / tools / tests).</summary>
        public void Configure(string newLabel, LevelEntry[] newDefaultLevels, WeaponTrackEntry[] newWeaponTracks)
        {
            label = newLabel ?? string.Empty;
            defaultLevels = newDefaultLevels ?? new LevelEntry[0];
            weaponTracks = newWeaponTracks ?? new WeaponTrackEntry[0];
        }

        public UpgradeDefinition ToDefinition()
        {
            var tracks = new List<UpgradeTrackDefinition>();
            if (weaponTracks != null)
            {
                for (int i = 0; i < weaponTracks.Length; i++)
                {
                    WeaponTrackEntry entry = weaponTracks[i];
                    if (entry == null || string.IsNullOrEmpty(entry.WeaponId))
                    {
                        continue;
                    }

                    tracks.Add(entry.ToDefinition());
                }
            }

            return new UpgradeDefinition(label, ConvertLevels(defaultLevels), tracks.ToArray());
        }

        private static UpgradeStepDefinition[] ConvertLevels(LevelEntry[] entries)
        {
            if (entries == null || entries.Length == 0)
            {
                return new UpgradeStepDefinition[0];
            }

            var steps = new UpgradeStepDefinition[entries.Length];
            for (int i = 0; i < entries.Length; i++)
            {
                steps[i] = entries[i] != null ? entries[i].ToDefinition() : new UpgradeStepDefinition(0, (StatModifier[])null);
            }

            return steps;
        }
    }
}
