// @trace DR-59 FR-05-01 FR-05-03 SYS-01
namespace ZombieDoomsday.Gameplay.Rounds
{
    using System.Collections.Generic;

    /// <summary>
    /// Spawn pacing for one round (pure C#). Builds a deterministic plan at Begin: zombie i
    /// spawns at FirstSpawnDelay + i * SpawnInterval unless a per-zombie override pins a
    /// fixed spawn time; each entry also carries its zombie kind and optional hatch id.
    /// Events are ordered by time (ties keep the lower zombie index), and Tick emits at most
    /// one request per call. A blocked alive cap keeps due events ready so the next free slot
    /// spawns immediately.
    /// </summary>
    public sealed class SpawnScheduler
    {
        private struct PlanEvent
        {
            public float Time;
            public int ZombieIndex;
            public string ZombieTypeId;
            public string HatchId;
        }

        private readonly List<PlanEvent> events = new List<PlanEvent>();
        private readonly List<SpawnRequest> legacyOutput = new List<SpawnRequest>(1);
        private int next;
        private int maxAlive;
        private float elapsed;

        public int TotalPlanned => events.Count;
        public int RemainingToSpawn => events.Count - next;
        public int SpawnedTotal => next;
        public bool AllSpawned => next >= events.Count;
        public int MaxAlive => maxAlive;

        /// <summary>Legacy entry: same pacing as a definition without overrides or hatch selection.</summary>
        public void Begin(int totalZombies, float spawnInterval, int aliveCap)
        {
            Begin(new RoundDefinition(totalZombies, spawnInterval, 0f, aliveCap, 1f, 1f, string.Empty, null, null));
        }

        public void Begin(RoundDefinition definition)
        {
            events.Clear();
            next = 0;
            elapsed = 0f;
            maxAlive = definition.MaxAlive < 1 ? 1 : definition.MaxAlive;
            int count = definition.ZombieCount < 0 ? 0 : definition.ZombieCount;
            float interval = definition.SpawnInterval < 0f ? 0f : definition.SpawnInterval;
            float firstDelay = definition.FirstSpawnDelay < 0f ? 0f : definition.FirstSpawnDelay;
            SpawnOverride[] overrides = definition.Overrides;
            for (int i = 0; i < count; i++)
            {
                var entry = new PlanEvent
                {
                    Time = firstDelay + i * interval,
                    ZombieIndex = i,
                    ZombieTypeId = definition.DefaultZombieTypeId ?? string.Empty,
                    HatchId = string.Empty
                };

                if (overrides != null)
                {
                    for (int o = 0; o < overrides.Length; o++)
                    {
                        SpawnOverride candidate = overrides[o];
                        if (candidate.Index != i)
                        {
                            continue;
                        }

                        if (candidate.HasCustomTime)
                        {
                            entry.Time = candidate.SpawnTime < 0f ? 0f : candidate.SpawnTime;
                        }

                        if (!string.IsNullOrEmpty(candidate.ZombieTypeId))
                        {
                            entry.ZombieTypeId = candidate.ZombieTypeId;
                        }

                        if (!string.IsNullOrEmpty(candidate.HatchId))
                        {
                            entry.HatchId = candidate.HatchId;
                        }
                    }
                }

                if (entry.Time < 0f)
                {
                    entry.Time = 0f;
                }

                events.Add(entry);
            }

            if (events.Count > 1)
            {
                events.Sort(CompareEvents);
            }
        }

        /// <summary>
        /// Emits at most one SpawnRequest into <paramref name="output"/> per call. Returns the
        /// number of requests appended (0 or 1).
        /// </summary>
        public int Tick(float deltaTime, int aliveCount, List<SpawnRequest> output)
        {
            if (output == null || AllSpawned)
            {
                return 0;
            }

            if (deltaTime > 0f)
            {
                elapsed += deltaTime;
            }

            if (aliveCount >= maxAlive)
            {
                return 0;
            }

            PlanEvent due = events[next];
            if (due.Time > elapsed)
            {
                return 0;
            }

            next++;
            output.Add(new SpawnRequest(due.ZombieTypeId, due.HatchId, due.ZombieIndex));
            return 1;
        }

        /// <summary>Legacy count-only tick (discards the request payload).</summary>
        public int Tick(float deltaTime, int aliveCount)
        {
            legacyOutput.Clear();
            return Tick(deltaTime, aliveCount, legacyOutput);
        }

        private static int CompareEvents(PlanEvent a, PlanEvent b)
        {
            int byTime = a.Time.CompareTo(b.Time);
            return byTime != 0 ? byTime : a.ZombieIndex.CompareTo(b.ZombieIndex);
        }
    }
}
