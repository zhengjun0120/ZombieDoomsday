// @trace DR-23 DR-24 SYS-01
namespace ZombieDoomsday.Config
{
    using System;
    using System.Collections.Generic;
    using ZombieDoomsday.Core.Diagnostics;

    /// <summary>
    /// Loaded and validated set of config assets. Loading validates stable unique config IDs
    /// up front; multiple instances of the same config type are allowed (e.g. several
    /// weapons) and are addressed by ID. Afterwards lookups are read-only.
    /// </summary>
    public sealed class ConfigCatalog
    {
        private readonly Dictionary<string, RuntimeConfigAsset> byId = new Dictionary<string, RuntimeConfigAsset>();

        public int Count => byId.Count;

        /// <summary>Validates and indexes the given assets. Throws ConfigValidationException on conflicts.</summary>
        public static ConfigCatalog Load(IEnumerable<RuntimeConfigAsset> assets)
        {
            var catalog = new ConfigCatalog();
            if (assets == null)
            {
                return catalog;
            }

            foreach (var asset in assets)
            {
                if (asset == null)
                {
                    throw new ConfigValidationException("config catalog contains a null asset reference");
                }

                var id = asset.ConfigId;
                if (string.IsNullOrWhiteSpace(id))
                {
                    throw new ConfigValidationException("config asset '" + asset.name + "' has an empty configId");
                }

                if (catalog.byId.TryGetValue(id, out var existing))
                {
                    throw new ConfigValidationException(
                        "duplicate configId '" + id + "' in assets '" + existing.name + "' and '" + asset.name + "'");
                }

                catalog.byId[id] = asset;
                GameLog.Info(GameLog.Config, "loaded config '" + id + "' (" + asset.GetType().Name + ")");
            }

            return catalog;
        }

        public T Get<T>(string configId) where T : RuntimeConfigAsset
        {
            if (!byId.TryGetValue(configId, out var asset))
            {
                throw new KeyNotFoundException("config id not found: '" + configId + "'");
            }

            if (!(asset is T typed))
            {
                throw new InvalidCastException(
                    "config '" + configId + "' is " + asset.GetType().Name + ", expected " + typeof(T).Name);
            }

            return typed;
        }

        /// <summary>
        /// Lookup for config types that have exactly one instance. Throws when the type has
        /// zero instances (KeyNotFoundException) or more than one (InvalidOperationException).
        /// </summary>
        public T GetSingle<T>() where T : RuntimeConfigAsset
        {
            T found = null;
            foreach (var asset in byId.Values)
            {
                if (!(asset is T typed))
                {
                    continue;
                }

                if (found != null)
                {
                    throw new InvalidOperationException(
                        "multiple configs of type " + typeof(T).Name + " loaded; use Get(configId) instead");
                }

                found = typed;
            }

            if (found == null)
            {
                throw new KeyNotFoundException("config type not found: " + typeof(T).Name);
            }

            return found;
        }
    }
}
