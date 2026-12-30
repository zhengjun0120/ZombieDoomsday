// @trace DR-58 DR-60 DR-61 DR-62 DR-63 FR-01-02 FR-01-03 FR-05-05 FR-05-06 SYS-01
namespace ZombieDoomsday.Gameplay.Rounds
{
    using System;
    using System.Collections.Generic;

    public enum RoundPhase
    {
        Intermission,
        Combat
    }

    /// <summary>
    /// Round state machine: Intermission (also before round 1) -> Combat -> cleared -> next
    /// round Intermission. Intermission is a rest phase that never auto-advances: the next
    /// round starts only when StartNextRound() is requested (Tab key / HUD top prompt).
    /// Alive counting is fed by the director on spawn and on one-shot zombie death; clear is
    /// detected only when every configured zombie has spawned and none is alive. Beyond the
    /// configured table the last row is reused.
    /// </summary>
    public sealed class RoundFlow
    {
        private readonly float restSeconds;
        private readonly RoundDefinition[] rounds;
        private readonly SpawnScheduler scheduler = new SpawnScheduler();
        private readonly List<SpawnRequest> discardBuffer = new List<SpawnRequest>(1);
        private int aliveZombies;

        public RoundFlow(float intermissionSeconds, RoundDefinition[] rounds)
        {
            restSeconds = intermissionSeconds < 0f ? 0f : intermissionSeconds;
            this.rounds = rounds != null && rounds.Length > 0
                ? rounds
                : new[] { new RoundDefinition(1, 1f, 1, 1f, 1f) };

            RoundNumber = 1;
            Phase = RoundPhase.Intermission;
            CurrentDefinition = ResolveDefinition(RoundNumber);
        }

        public RoundPhase Phase { get; private set; }
        public int RoundNumber { get; private set; }
        public int AliveZombies => aliveZombies;
        public int RemainingEnemies => Phase == RoundPhase.Combat ? aliveZombies + scheduler.RemainingToSpawn : 0;
        public RoundDefinition CurrentDefinition { get; private set; }

        /// <summary>True while the rest phase is waiting for the player to start the pending round.</summary>
        public bool CanStartNextRound => Phase == RoundPhase.Intermission;

        public event Action<int> RoundStarted;
        public event Action<int, float> IntermissionStarted;
        public event Action<int> RoundCleared;

        /// <summary>Resets to round 1 intermission for a fresh session.</summary>
        public void StartNewSession()
        {
            aliveZombies = 0;
            RoundNumber = 1;
            Phase = RoundPhase.Intermission;
            CurrentDefinition = ResolveDefinition(RoundNumber);
            IntermissionStarted?.Invoke(RoundNumber, restSeconds);
        }

        /// <summary>
        /// Intermission only: leaves the rest phase and begins the pending round. Driven by
        /// the Tab key / HUD prompt; returns false while a round is already in combat.
        /// </summary>
        public bool StartNextRound()
        {
            if (Phase != RoundPhase.Intermission)
            {
                return false;
            }

            BeginCombat();
            return true;
        }

        /// <summary>Combat only. Returns how many zombies should be spawned this call (0 or 1).</summary>
        public int RequestSpawns(float deltaTime)
        {
            discardBuffer.Clear();
            return RequestSpawns(deltaTime, discardBuffer);
        }

        /// <summary>
        /// Combat only. Appends the spawn requests due this call (at most one) to
        /// <paramref name="output"/>; each request carries the zombie kind, optional fixed
        /// hatch id and zombie index for the round definition.
        /// </summary>
        public int RequestSpawns(float deltaTime, List<SpawnRequest> output)
        {
            if (Phase != RoundPhase.Combat || output == null)
            {
                return 0;
            }

            int count = scheduler.Tick(deltaTime, aliveZombies, output);
            aliveZombies += count;
            return count;
        }

        /// <summary>
        /// Registers a zombie spawned outside the round schedule (e.g. a boss spawn zone) in
        /// the alive counter while a round is in combat, so the round cannot clear before it
        /// dies. Returns false during intermission (the zombie is then outside round counting).
        /// </summary>
        public bool NotifyExternalSpawn()
        {
            if (Phase != RoundPhase.Combat)
            {
                return false;
            }

            aliveZombies++;
            return true;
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
            CurrentDefinition = ResolveDefinition(RoundNumber);
            IntermissionStarted?.Invoke(RoundNumber, restSeconds);
        }

        private void BeginCombat()
        {
            var definition = ResolveDefinition(RoundNumber);
            CurrentDefinition = definition;
            scheduler.Begin(definition);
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
