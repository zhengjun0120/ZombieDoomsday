// @trace DR-114 DR-116 SYS-04
namespace ZombieDoomsday.EditModeTests
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Zombies;

    public sealed class CrowdAvoidanceTests
    {
        [Test]
        public void Steer_WithoutNeighbours_KeepsDirection()
        {
            Vector2 dir = CrowdAvoidance.Steer(Vector2.right, Vector2.zero, null);
            Assert.AreEqual(1f, dir.x, 0.0001f);
            Assert.AreEqual(0f, dir.y, 0.0001f);
        }

        [Test]
        public void Steer_NeighbourDeadAhead_QueuesInsteadOfPushing()
        {
            var others = new List<Vector2> { new Vector2(0.72f, 0f) };
            Vector2 dir = CrowdAvoidance.Steer(Vector2.right, Vector2.zero, others);
            Assert.AreEqual(0f, dir.magnitude, 0.0001f, "a body directly ahead cancels the move: wait in queue");
        }

        [Test]
        public void Steer_NeighbourNearAhead_SlowsDownWithoutReversing()
        {
            var others = new List<Vector2> { new Vector2(0.9f, 0f) };
            Vector2 dir = CrowdAvoidance.Steer(Vector2.right, Vector2.zero, others);
            Assert.Greater(dir.x, 0f, "never pushed backwards");
            Assert.Less(dir.magnitude, 1f, "closing in on a neighbour slows the zombie down");
        }

        [Test]
        public void Steer_NeighbourAheadOffAxis_SlidesSideways()
        {
            var others = new List<Vector2> { new Vector2(0.72f, 0.25f) };
            Vector2 dir = CrowdAvoidance.Steer(Vector2.right, Vector2.zero, others);
            Assert.Greater(dir.x, 0f, "still makes forward progress");
            Assert.Less(dir.y, 0f, "steers away from the neighbour on the +y side");
        }

        [Test]
        public void Steer_FarNeighbour_IsIgnored()
        {
            var others = new List<Vector2> { new Vector2(CrowdAvoidance.DefaultRadius + 0.1f, 0f) };
            Vector2 dir = CrowdAvoidance.Steer(Vector2.right, Vector2.zero, others);
            Assert.AreEqual(1f, dir.x, 0.0001f);
            Assert.AreEqual(0f, dir.y, 0.0001f);
        }

        [Test]
        public void Steer_ExactOverlap_ProducesDeterministicSideStep()
        {
            var others = new List<Vector2> { Vector2.zero };
            Vector2 dir = CrowdAvoidance.Steer(Vector2.right, Vector2.zero, others);
            Assert.AreEqual(1f, dir.magnitude, 0.0001f, "result is clamped to unit speed");
            Assert.Less(dir.x, 0.5f, "overlap pushes mostly perpendicular to the path");
            Assert.AreEqual(1, Mathf.Sign(dir.y), "the side step is deterministic");
        }
    }
}
