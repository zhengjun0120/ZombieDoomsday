// @trace DR-43 DR-51 FR-03-08 SYS-03
namespace ZombieDoomsday.Gameplay.Stats
{
    using System.Collections.Generic;

    /// <summary>
    /// Unified attribute settlement pipeline (pure C#). Every modification source has a
    /// stable id and contributes modifiers; Evaluate = (base + sum(Add)) * product(Multiply).
    /// Removing a source only affects its own modifiers.
    /// </summary>
    public sealed class StatBlock
    {
        private readonly Dictionary<string, StatModifier[]> sources = new Dictionary<string, StatModifier[]>();

        public int SourceCount => sources.Count;

        public bool AddSource(string sourceId, IReadOnlyList<StatModifier> modifiers)
        {
            if (string.IsNullOrEmpty(sourceId) || modifiers == null || sources.ContainsKey(sourceId))
            {
                return false;
            }

            var copy = new StatModifier[modifiers.Count];
            for (int i = 0; i < modifiers.Count; i++)
            {
                copy[i] = modifiers[i];
            }

            sources[sourceId] = copy;
            return true;
        }

        public bool RemoveSource(string sourceId)
        {
            return !string.IsNullOrEmpty(sourceId) && sources.Remove(sourceId);
        }

        public bool HasSource(string sourceId)
        {
            return !string.IsNullOrEmpty(sourceId) && sources.ContainsKey(sourceId);
        }

        public float Evaluate(StatId stat, float baseValue)
        {
            float add = 0f;
            float multiply = 1f;
            foreach (var modifiers in sources.Values)
            {
                for (int i = 0; i < modifiers.Length; i++)
                {
                    var modifier = modifiers[i];
                    if (modifier.Stat != stat)
                    {
                        continue;
                    }

                    if (modifier.Op == ModifierOp.Add)
                    {
                        add += modifier.Value;
                    }
                    else
                    {
                        multiply *= modifier.Value;
                    }
                }
            }

            return (baseValue + add) * multiply;
        }

        public void Clear()
        {
            sources.Clear();
        }
    }
}
