// @trace DR-151 DR-155 FR-10-06 SYS-02 SYS-10
namespace ZombieDoomsday.Gameplay.Drinks
{
    using System;
    using UnityEngine;
    using ZombieDoomsday.Config;

    public readonly struct ReviveGrantEntry
    {
        public readonly int Round;
        public readonly int Count;

        public ReviveGrantEntry(int round, int count)
        {
            Round = round;
            Count = count < 0 ? 0 : count;
        }
    }

    public readonly struct ReviveDefinition
    {
        public readonly ReviveGrantEntry[] Grants;
        public readonly float InvulnerabilitySeconds;

        public ReviveDefinition(ReviveGrantEntry[] grants, float invulnerabilitySeconds)
        {
            Grants = grants ?? new ReviveGrantEntry[0];
            InvulnerabilitySeconds = invulnerabilitySeconds < 0f ? 0f : invulnerabilitySeconds;
        }
    }

    /// <summary>
    /// Fixed revive rationing: revives are granted at configured rounds and are never sold
    /// or dropped. invulnerabilitySeconds is the short post-revive protection window.
    /// </summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Revive Config", fileName = "ReviveConfig")]
    public sealed class ReviveConfigAsset : RuntimeConfigAsset
    {
        [Serializable]
        public sealed class GrantEntry
        {
            public int round = 3;
            public int count = 1;
        }

        [SerializeField] private GrantEntry[] grants = new GrantEntry[0];
        [SerializeField] private float invulnerabilitySeconds = 1.5f;

        public ReviveDefinition ToDefinition()
        {
            var entries = new ReviveGrantEntry[grants != null ? grants.Length : 0];
            for (int i = 0; i < entries.Length; i++)
            {
                GrantEntry entry = grants[i];
                entries[i] = new ReviveGrantEntry(entry != null ? entry.round : 0, entry != null ? entry.count : 0);
            }

            return new ReviveDefinition(entries, invulnerabilitySeconds);
        }
    }
}
