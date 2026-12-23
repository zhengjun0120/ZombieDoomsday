// @trace DR-36 SYS-14
namespace ZombieDoomsday.EditModeTests
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Core.Diagnostics;
    using ZombieDoomsday.Core.Pooling;

    public sealed class ObjectPoolTests
    {
        private sealed class TestItem
        {
            public int Id;
        }

        private readonly List<(string Tag, LogType Type, string Message)> logs = new List<(string, LogType, string)>();

        [SetUp]
        public void SetUp()
        {
            logs.Clear();
            GameLog.SetSink((tag, type, message) => logs.Add((tag, type, message)));
        }

        [TearDown]
        public void TearDown()
        {
            GameLog.SetSink(null);
        }

        [Test]
        public void Prewarm_ReusesInstances()
        {
            int created = 0;
            var pool = new ObjectPool<TestItem>(() =>
            {
                created++;
                return new TestItem { Id = created };
            }, prewarm: 2);

            Assert.AreEqual(2, created);
            Assert.AreEqual(2, pool.InactiveCount);
            Assert.AreEqual(0, pool.ActiveCount);

            var a = pool.Get();
            var b = pool.Get();
            Assert.AreEqual(2, created, "prewarmed instances must be reused");
            Assert.AreEqual(2, pool.ActiveCount);
            Assert.AreNotSame(a, b);
        }

        [Test]
        public void Release_ThenGet_ReturnsSameInstance()
        {
            int created = 0;
            var pool = new ObjectPool<TestItem>(() => new TestItem { Id = ++created });

            var item = pool.Get();
            pool.Release(item);
            Assert.AreEqual(0, pool.ActiveCount, "released item is no longer active");
            Assert.AreEqual(1, pool.InactiveCount);

            var again = pool.Get();
            Assert.AreSame(item, again);
            Assert.AreEqual(1, created);
        }

        [Test]
        public void DuplicateRelease_IsRefused_AndLogged()
        {
            var pool = new ObjectPool<TestItem>(() => new TestItem());
            var item = pool.Get();
            pool.Release(item);
            pool.Release(item);

            Assert.AreEqual(0, pool.ActiveCount);
            Assert.AreEqual(1, pool.InactiveCount, "second release must not duplicate the inactive entry");
            Assert.AreEqual(1, logs.Count, "duplicate release is logged as a warning");
            Assert.AreEqual(LogType.Warning, logs[0].Type);
        }

        [Test]
        public void ForeignRelease_IsRefused()
        {
            var pool = new ObjectPool<TestItem>(() => new TestItem());
            pool.Release(new TestItem());

            Assert.AreEqual(0, pool.TotalCount);
            Assert.AreEqual(1, logs.Count);
        }

        [Test]
        public void Clear_ReleasesActiveThroughCallback_AndDropsAll()
        {
            int released = 0;
            var pool = new ObjectPool<TestItem>(() => new TestItem(), null, _ => released++);
            var a = pool.Get();
            pool.Get();

            pool.Clear();

            Assert.AreEqual(2, released);
            Assert.AreEqual(0, pool.TotalCount);
            Assert.IsFalse(pool.IsActive(a));
        }
    }
}
