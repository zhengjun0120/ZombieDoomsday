// @trace DR-59 DR-61 DR-62 DR-121 FR-05-01 FR-05-03 SYS-01
namespace ZombieDoomsday.Gameplay.Rounds
{
    using System;
    using UnityEngine;
    using ZombieDoomsday.Config;

    /// <summary>
    /// Round table tuned in the Inspector by RoundConfigAssetInspector. Each round sets the
    /// zombie count, interval pacing (augmented by optional per-zombie overrides that pin a
    /// fixed spawn time / zombie kind / hatch), the alive cap, stat multipliers, the default
    /// zombie kind and the allowed hatches (empty = every unlocked hatch).
    /// </summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Round Config", fileName = "RoundConfig")]
    public sealed class RoundConfigAsset : RuntimeConfigAsset
    {
        [Serializable]
        public sealed class SpawnOverrideEntry
        {
            [Tooltip("0-based index of the zombie within this round (0 = first zombie).")]
            public int zombieIndex;
            [Tooltip("When enabled, this zombie spawns at spawnTime seconds instead of the interval schedule.")]
            public bool useCustomTime;
            [Tooltip("Seconds from round start.")]
            public float spawnTime;
            [Tooltip("Zombie kind configId; empty = the round's default kind.")]
            public string zombieTypeId = "";
            [Tooltip("Hatch id to spawn from; empty = rotation across eligible hatches.")]
            public string hatchId = "";
        }

        [Serializable]
        public sealed class RoundEntry
        {
            public int zombieCount = 1;
            public float spawnInterval = 1f;
            [Tooltip("Delay before the first interval-spawned zombie (seconds).")]
            public float firstSpawnDelay = 0f;
            public int maxAlive = 1;
            public float healthMultiplier = 1f;
            public float speedMultiplier = 1f;
            [Tooltip("Zombie kind configId used by interval spawns and by overrides without a kind; empty = first zombie config on the director.")]
            public string defaultZombieTypeId = "";
            [Tooltip("Allowed hatch ids for this round; empty = every unlocked hatch.")]
            public string[] allowedHatchIds = new string[0];
            [Tooltip("Optional per-zombie overrides (fixed spawn time, zombie kind, hatch).")]
            public SpawnOverrideEntry[] overrides = new SpawnOverrideEntry[0];
        }

        [SerializeField] private float intermissionSeconds = 3f;
        [SerializeField] private RoundEntry[] rounds = new RoundEntry[0];

        public float IntermissionSeconds => intermissionSeconds;
        public int RoundCount => rounds != null ? rounds.Length : 0;

        public RoundDefinition[] ToDefinitions()
        {
            if (rounds == null || rounds.Length == 0)
            {
                return new RoundDefinition[0];
            }

            var result = new RoundDefinition[rounds.Length];
            for (int i = 0; i < rounds.Length; i++)
            {
                RoundEntry entry = rounds[i];
                if (entry == null)
                {
                    result[i] = new RoundDefinition(1, 1f, 1, 1f, 1f);
                    continue;
                }

                SpawnOverride[] overrides = null;
                if (entry.overrides != null && entry.overrides.Length > 0)
                {
                    var converted = new System.Collections.Generic.List<SpawnOverride>();
                    for (int o = 0; o < entry.overrides.Length; o++)
                    {
                        SpawnOverrideEntry item = entry.overrides[o];
                        if (item == null)
                        {
                            continue;
                        }

                        converted.Add(new SpawnOverride(
                            item.zombieIndex,
                            item.useCustomTime,
                            item.spawnTime,
                            item.zombieTypeId,
                            item.hatchId));
                    }

                    overrides = converted.ToArray();
                }

                result[i] = new RoundDefinition(
                    entry.zombieCount,
                    entry.spawnInterval,
                    entry.firstSpawnDelay,
                    entry.maxAlive,
                    entry.healthMultiplier,
                    entry.speedMultiplier,
                    entry.defaultZombieTypeId,
                    entry.allowedHatchIds,
                    overrides);
            }

            return result;
        }
    }
}
