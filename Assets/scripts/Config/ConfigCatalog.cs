// @trace DR-23 DR-24 SYS-01
namespace ZombieDoomsday.Config
{
    using System;
    using System.Collections.Generic;
    using ZombieDoomsday.Core.Diagnostics;

    /// <summary>
    /// Loaded and validated set of config assets. Loading validates stable IDs,
    /// duplicate IDs and duplicate types up front; afterwards lookups are read-only.
    /// </summary>
    public sealed class ConfigCatalog
    {
        private readonly Dictionary<string, RuntimeConfigAsset> byId = new Dictionary<string, RuntimeConfigAsset>();
        private readonly Dictionary<System.Type, RuntimeConfigAsset> byType = new Dictionary<System.Type, RuntimeConfigAsset>();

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

                var type = asset.GetType();
                if (catalog.byType.TryGetValue(type, out var existingOfType))
                {
                    throw new ConfigValidationException(
                        "duplicate config type " + type.Name + " in assets '" + existingOfType.name + "' and '" + asset.name + "'");
                }

                catalog.byId[id] = asset;
                catalog.byType[type] = asset;
                GameLog.Info(GameLog.Config, "loaded config '" + id + "' (" + type.Name + ")");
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

        /// <summary>Single-instance lookup: this batch allows at most one asset per config type.</summary>
        public T GetSingle<T>() where T : RuntimeConfigAsset
        {
            if (!byType.TryGetValue(typeof(T), out var asset))
            {
                throw new KeyNotFoundException("config type not found: " + typeof(T).Name);
            }

            return (T)asset;
        }
    }
}
