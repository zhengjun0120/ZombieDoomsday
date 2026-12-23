// @trace DR-59 DR-61 DR-62 SYS-01
namespace ZombieDoomsday.Gameplay.Rounds
{
    using System;
    using UnityEngine;
    using ZombieDoomsday.Config;

    /// <summary>
    /// Round table. All entries are placeholder values supplied by CombatSceneBuilder
    /// and meant to be replaced by numeric design without code changes.
    /// </summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Round Config", fileName = "RoundConfig")]
    public sealed class RoundConfigAsset : RuntimeConfigAsset
    {
        [Serializable]
        public sealed class RoundEntry
        {
            public int zombieCount = 1;
            public float spawnInterval = 1f;
            public int maxAlive = 1;
            public float healthMultiplier = 1f;
            public float speedMultiplier = 1f;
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
                var entry = rounds[i];
                result[i] = new RoundDefinition(
                    entry.zombieCount,
                    entry.spawnInterval,
                    entry.maxAlive,
                    entry.healthMultiplier,
                    entry.speedMultiplier);
            }

            return result;
        }
    }
}
