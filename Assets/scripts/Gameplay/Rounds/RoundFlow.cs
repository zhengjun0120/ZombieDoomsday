// @trace DR-58 DR-60 DR-61 DR-62 DR-63 FR-01-02 FR-01-03 FR-05-05 FR-05-06 SYS-01
namespace ZombieDoomsday.Gameplay.Rounds
{
    using System;

    public enum RoundPhase
    {
        Intermission,
        Combat
    }

    /// <summary>
    /// Round state machine: Intermission (also used before round 1) -> Combat -> cleared
    /// -> next round Intermission. Alive counting is fed by the director on spawn and on
    /// one-shot zombie death; clear is detected only when every configured zombie has
    /// spawned and none is alive. Beyond the configured table the last row is reused.
    /// </summary>
    public sealed class RoundFlow
    {
        private readonly float intermissionSeconds;
        private readonly RoundDefinition[] rounds;
        private readonly SpawnScheduler scheduler = new SpawnScheduler();
        private int aliveZombies;

        public RoundFlow(float intermissionSeconds, RoundDefinition[] rounds)
        {
            this.intermissionSeconds = intermissionSeconds < 0f ? 0f : intermissionSeconds;
            this.rounds = rounds != null && rounds.Length > 0
                ? rounds
                : new[] { new RoundDefinition(1, 1f, 1, 1f, 1f) };

            RoundNumber = 1;
            Phase = RoundPhase.Intermission;
            IntermissionRemaining = this.intermissionSeconds;
            CurrentDefinition = ResolveDefinition(RoundNumber);
        }

        public RoundPhase Phase { get; private set; }
        public int RoundNumber { get; private set; }
        public float IntermissionRemaining { get; private set; }
        public int AliveZombies => aliveZombies;
        public RoundDefinition CurrentDefinition { get; private set; }

        public event Action<int> RoundStarted;
        public event Action<int, float> IntermissionStarted;
        public event Action<int> RoundCleared;

        /// <summary>Resets to round 1 intermission for a fresh session.</summary>
        public void StartNewSession()
        {
            aliveZombies = 0;
            RoundNumber = 1;
            Phase = RoundPhase.Intermission;
            IntermissionRemaining = intermissionSeconds;
            CurrentDefinition = ResolveDefinition(RoundNumber);
            IntermissionStarted?.Invoke(RoundNumber, intermissionSeconds);
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || Phase != RoundPhase.Intermission)
            {
                return;
            }

            IntermissionRemaining -= deltaTime;
            if (IntermissionRemaining > 0f)
            {
                return;
            }

            IntermissionRemaining = 0f;
            BeginCombat();
        }

        /// <summary>Combat only. Returns how many zombies should be spawned this call (0 or 1).</summary>
        public int RequestSpawns(float deltaTime)
        {
            if (Phase != RoundPhase.Combat)
            {
                return 0;
            }

            int count = scheduler.Tick(deltaTime, aliveZombies);
            aliveZombies += count;
            return count;
        }

        public void NotifyZombieDied()
        {
            if (Phase != RoundPhase.Combat)
            {
                return;
            }

            if (aliveZombies > 0)
            {
                aliveZombies--;
            }

            if (!scheduler.AllSpawned || aliveZombies > 0)
            {
                return;
            }

            RoundCleared?.Invoke(RoundNumber);
            RoundNumber++;
            Phase = RoundPhase.Intermission;
            IntermissionRemaining = intermissionSeconds;
            CurrentDefinition = ResolveDefinition(RoundNumber);
            IntermissionStarted?.Invoke(RoundNumber, intermissionSeconds);
        }

        private void BeginCombat()
        {
            var definition = ResolveDefinition(RoundNumber);
            CurrentDefinition = definition;
            scheduler.Begin(definition.ZombieCount, definition.SpawnInterval, definition.MaxAlive);
            aliveZombies = 0;
            Phase = RoundPhase.Combat;
            RoundStarted?.Invoke(RoundNumber);
        }

        private RoundDefinition ResolveDefinition(int roundNumber)
        {
            int index = roundNumber - 1;
            if (index < 0)
            {
                index = 0;
            }

            if (index >= rounds.Length)
            {
                index = rounds.Length - 1;
            }

            return rounds[index];
        }
    }
}
