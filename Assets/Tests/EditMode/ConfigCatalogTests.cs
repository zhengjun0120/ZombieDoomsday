// @trace DR-22 DR-23 DR-24
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEditor;
    using UnityEngine;
    using ZombieDoomsday.Config;

    public sealed class ConfigCatalogTests
    {
        private sealed class TestConfigA : RuntimeConfigAsset
        {
        }

        private sealed class TestConfigB : RuntimeConfigAsset
        {
        }

        private static T Create<T>(string configId, string assetName) where T : RuntimeConfigAsset
        {
            var asset = ScriptableObject.CreateInstance<T>();
            asset.name = assetName;
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("configId").stringValue = configId;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }

        [Test]
        public void DuplicateId_ThrowsWithBothAssetNames()
        {
            var alpha = Create<TestConfigA>("dup.id", "Alpha");
            var beta = Create<TestConfigB>("dup.id", "Beta");

            var ex = Assert.Throws<ConfigValidationException>(
                () => ConfigCatalog.Load(new RuntimeConfigAsset[] { alpha, beta }));

            StringAssert.Contains("Alpha", ex.Message);
            StringAssert.Contains("Beta", ex.Message);
            StringAssert.Contains("dup.id", ex.Message);
        }

        [Test]
        public void EmptyId_IsRejected()
        {
            var asset = Create<TestConfigA>(" ", "Blank");

            var ex = Assert.Throws<ConfigValidationException>(
                () => ConfigCatalog.Load(new RuntimeConfigAsset[] { asset }));

            StringAssert.Contains("Blank", ex.Message);
        }

        [Test]
        public void NullAsset_IsRejected()
        {
            Assert.Throws<ConfigValidationException>(
                () => ConfigCatalog.Load(new RuntimeConfigAsset[] { null }));
        }

        [Test]
        public void MultipleInstancesOfSameType_AreAllowed_WithDistinctIds()
        {
            var first = Create<TestConfigA>("a.one", "First");
            var second = Create<TestConfigA>("a.two", "Second");

            var catalog = ConfigCatalog.Load(new RuntimeConfigAsset[] { first, second });

            Assert.AreEqual(2, catalog.Count);
            Assert.AreSame(first, catalog.Get<TestConfigA>("a.one"));
            Assert.AreSame(second, catalog.Get<TestConfigA>("a.two"));
        }

        [Test]
        public void GetSingle_ThrowsWhenTypeHasMultipleInstances()
        {
            var first = Create<TestConfigA>("a.one", "First");
            var second = Create<TestConfigA>("a.two", "Second");
            var catalog = ConfigCatalog.Load(new RuntimeConfigAsset[] { first, second });

            Assert.Throws<System.InvalidOperationException>(() => catalog.GetSingle<TestConfigA>());
        }

        [Test]
        public void Get_ById_And_ByType_Work()
        {
            var a = Create<TestConfigA>("core.a", "AssetA");
            var b = Create<TestConfigB>("core.b", "AssetB");
            var catalog = ConfigCatalog.Load(new RuntimeConfigAsset[] { a, b });

            Assert.AreEqual(2, catalog.Count);
            Assert.AreSame(a, catalog.Get<TestConfigA>("core.a"));
            Assert.AreSame(b, catalog.Get<TestConfigB>("core.b"));
            Assert.AreSame(a, catalog.GetSingle<TestConfigA>());
            Assert.AreSame(b, catalog.GetSingle<TestConfigB>());
        }

        [Test]
        public void Get_UnknownId_Throws()
        {
            var a = Create<TestConfigA>("core.a", "AssetA");
            var catalog = ConfigCatalog.Load(new RuntimeConfigAsset[] { a });

            Assert.Throws<System.Collections.Generic.KeyNotFoundException>(() => catalog.Get<TestConfigA>("missing"));
        }

        [Test]
        public void Get_WrongType_Throws()
        {
            var a = Create<TestConfigA>("core.a", "AssetA");
            var catalog = ConfigCatalog.Load(new RuntimeConfigAsset[] { a });

            Assert.Throws<System.InvalidCastException>(() => catalog.Get<TestConfigB>("core.a"));
        }
    }
}
