// @trace DR-59 DR-62 DR-121 FR-05-01 FR-05-03 SYS-01
namespace ZombieDoomsday.Gameplay.Rounds
{
    /// <summary>
    /// Per-zombie override inside a round: the zombie at <see cref="Index"/> (0-based within
    /// the round's zombie count) can use a fixed spawn time instead of the interval schedule
    /// and/or a specific zombie kind or hatch. Empty strings mean "use the round default".
    /// </summary>
    public readonly struct SpawnOverride
    {
        public readonly int Index;
        public readonly bool HasCustomTime;
        public readonly float SpawnTime;
        public readonly string ZombieTypeId;
        public readonly string HatchId;

        public SpawnOverride(int index, bool hasCustomTime, float spawnTime, string zombieTypeId, string hatchId)
        {
            Index = index;
            HasCustomTime = hasCustomTime;
            SpawnTime = spawnTime;
            ZombieTypeId = zombieTypeId ?? string.Empty;
            HatchId = hatchId ?? string.Empty;
        }
    }

    /// <summary>One spawn request emitted by the round scheduler (which zombie kind, optional hatch).</summary>
    public readonly struct SpawnRequest
    {
        public readonly string ZombieTypeId;
        public readonly string HatchId;
        public readonly int ZombieIndex;

        public SpawnRequest(string zombieTypeId, string hatchId, int zombieIndex)
        {
            ZombieTypeId = zombieTypeId ?? string.Empty;
            HatchId = hatchId ?? string.Empty;
            ZombieIndex = zombieIndex;
        }
    }

    /// <summary>
    /// Round definition (pure data): zombie count, default interval pacing, optional first
    /// delay, alive cap, round-wide stat multipliers, default zombie kind, allowed hatches
    /// (empty = every unlocked hatch) and per-zombie spawn overrides.
    /// </summary>
    public readonly struct RoundDefinition
    {
        private static readonly string[] NoHatches = new string[0];
        private static readonly SpawnOverride[] NoOverrides = new SpawnOverride[0];

        public readonly int ZombieCount;
        public readonly float SpawnInterval;
        public readonly float FirstSpawnDelay;
        public readonly int MaxAlive;
        public readonly float HealthMultiplier;
        public readonly float SpeedMultiplier;
        public readonly string DefaultZombieTypeId;
        public readonly string[] AllowedHatchIds;
        public readonly SpawnOverride[] Overrides;

        /// <summary>Legacy simple round: interval pacing starting immediately, default kind, all unlocked hatches.</summary>
        public RoundDefinition(int zombieCount, float spawnInterval, int maxAlive, float healthMultiplier, float speedMultiplier)
            : this(zombieCount, spawnInterval, 0f, maxAlive, healthMultiplier, speedMultiplier, string.Empty, NoHatches, NoOverrides)
        {
        }

        public RoundDefinition(
            int zombieCount,
            float spawnInterval,
            float firstSpawnDelay,
            int maxAlive,
            float healthMultiplier,
            float speedMultiplier,
            string defaultZombieTypeId,
            string[] allowedHatchIds,
            SpawnOverride[] overrides)
        {
            ZombieCount = zombieCount < 0 ? 0 : zombieCount;
            SpawnInterval = spawnInterval < 0f ? 0f : spawnInterval;
            FirstSpawnDelay = firstSpawnDelay < 0f ? 0f : firstSpawnDelay;
            MaxAlive = maxAlive < 1 ? 1 : maxAlive;
            HealthMultiplier = healthMultiplier;
            SpeedMultiplier = speedMultiplier;
            DefaultZombieTypeId = defaultZombieTypeId ?? string.Empty;
            AllowedHatchIds = allowedHatchIds ?? NoHatches;
            Overrides = overrides ?? NoOverrides;
        }
    }
}
