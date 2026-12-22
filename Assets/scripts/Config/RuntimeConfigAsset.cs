// @trace DR-22 DR-24
namespace ZombieDoomsday.Config
{
    using UnityEngine;

    /// <summary>
    /// Base class for all config assets. Configs are read-only at runtime (RL-05):
    /// gameplay systems must never serialize changes back into these objects.
    /// configId is the stable logical identifier - rename the asset freely.
    /// </summary>
    public abstract class RuntimeConfigAsset : ScriptableObject
    {
        [SerializeField] private string configId;

        public string ConfigId => configId ?? string.Empty;
    }
}
