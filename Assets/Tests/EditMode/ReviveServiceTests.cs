// @trace DR-151 DR-152 DR-154 DR-158 FR-10-06 FR-10-07 SYS-10 SYS-02
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Gameplay.Drinks;

    public sealed class ReviveServiceTests
    {
        private static ReviveDefinition Definition()
        {
            return new ReviveDefinition(new[] { new ReviveGrantEntry(3, 1), new ReviveGrantEntry(6, 1) }, 1.5f);
        }

        [Test]
        public void RoundMatches_GrantOnce_AndNeverRepeat()
        {
            var service = new ReviveService(Definition());
            Assert.AreEqual(0, service.Available);
            Assert.AreEqual(0, service.OnRoundStarted(1));
            Assert.AreEqual(1, service.OnRoundStarted(3));
            Assert.AreEqual(1, service.Available);
            Assert.AreEqual(0, service.OnRoundStarted(3), "same node is granted only once");
            Assert.AreEqual(1, service.Available);
            Assert.AreEqual(1, service.OnRoundStarted(6));
            Assert.AreEqual(2, service.Available);
            Assert.AreEqual(1.5f, service.InvulnerabilitySeconds, 0.0001f);
        }

        [Test]
        public void TryConsume_DecrementsAndStopsAtZero()
        {
            var service = new ReviveService(Definition());
            Assert.IsFalse(service.TryConsume());
            service.OnRoundStarted(3);
            Assert.IsTrue(service.TryConsume());
            Assert.AreEqual(0, service.Available);
            Assert.IsFalse(service.TryConsume());
        }

        [Test]
        public void MultipleGrants_AtSameNode_AddAll_OnlyOnce()
        {
            var service = new ReviveService(new ReviveDefinition(new[] { new ReviveGrantEntry(2, 2) }, 0f));
            Assert.AreEqual(2, service.OnRoundStarted(2));
            Assert.AreEqual(2, service.Available);
            Assert.AreEqual(0, service.OnRoundStarted(2));
        }

        [Test]
        public void Reset_ClearsAvailableAndGrantedNodes()
        {
            var service = new ReviveService(Definition());
            service.OnRoundStarted(3);
            service.Reset();
            Assert.AreEqual(0, service.Available);
            Assert.AreEqual(1, service.OnRoundStarted(3), "node can be granted again after reset");
        }
    }
}
