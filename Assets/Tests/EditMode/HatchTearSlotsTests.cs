// @trace DR-108 DR-114 AC-B4-01 SYS-04
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Map;

    public sealed class HatchTearSlotsTests
    {
        // Hatch a_1 geometry: exit cell (-13, 2) -> centre (-12.5, 2.5); pocket spans
        // world x [-15, -13], y [1, 4]; zombie collider radius is 0.32.
        private static readonly Vector2 ExitCenterA = new Vector2(-12.5f, 2.5f);
        private static readonly Vector2 SpawnA = new Vector2(-14.5f, 2.5f);
        private static readonly Vector2 TearA = new Vector2(-13.8f, 2.5f);

        // Hatch b_1 geometry: exit cell (29, 2) -> centre (29.5, 2.5); pocket spans
        // world x [30, 32], y [1, 4].
        private static readonly Vector2 ExitCenterB = new Vector2(29.5f, 2.5f);
        private static readonly Vector2 SpawnB = new Vector2(30.5f, 2.5f);
        private static readonly Vector2 TearB = new Vector2(30.8f, 2.5f);

        private const float ZombieRadius = 0.32f;
        private const float TwoZombieRadii = ZombieRadius * 2f;

        [Test]
        public void FourSlots_AreDistinct_AndNeverOverlapEachOther()
        {
            for (int i = 0; i < HatchTearSlots.SlotCount; i++)
            {
                Vector2 a = HatchTearSlots.PositionFor(TearA, ExitCenterA, SpawnA, i);
                for (int j = i + 1; j < HatchTearSlots.SlotCount; j++)
                {
                    Vector2 b = HatchTearSlots.PositionFor(TearA, ExitCenterA, SpawnA, j);
                    Assert.GreaterOrEqual(
                        Vector2.Distance(a, b),
                        TwoZombieRadii,
                        "slots " + i + " and " + j + " are closer than two zombie radii");
                }
            }
        }

        [Test]
        public void WestPocketSlots_StayInsidePocket_AndClearOfTheHatchCell()
        {
            for (int i = 0; i < HatchTearSlots.SlotCount; i++)
            {
                Vector2 slot = HatchTearSlots.PositionFor(TearA, ExitCenterA, SpawnA, i);
                Assert.GreaterOrEqual(slot.x - ZombieRadius, -15f, "slot " + i + " leaves the pocket west edge");
                Assert.LessOrEqual(slot.x + ZombieRadius, -13f, "slot " + i + " enters the hatch cell");
                Assert.GreaterOrEqual(slot.y - ZombieRadius, 1f, "slot " + i + " leaves the pocket south edge");
                Assert.LessOrEqual(slot.y + ZombieRadius, 4f, "slot " + i + " leaves the pocket north edge");
            }
        }

        [Test]
        public void EastPocketSlots_AreMirrored_AndStayInsidePocket()
        {
            for (int i = 0; i < HatchTearSlots.SlotCount; i++)
            {
                Vector2 slot = HatchTearSlots.PositionFor(TearB, ExitCenterB, SpawnB, i);
                Assert.GreaterOrEqual(slot.x - ZombieRadius, 30f, "slot " + i + " enters the hatch cell");
                Assert.LessOrEqual(slot.x + ZombieRadius, 32f, "slot " + i + " leaves the pocket east edge");
                Assert.GreaterOrEqual(slot.y - ZombieRadius, 1f, "slot " + i + " leaves the pocket south edge");
                Assert.LessOrEqual(slot.y + ZombieRadius, 4f, "slot " + i + " leaves the pocket north edge");
            }
        }

        [Test]
        public void SlotIndex_WrapsAround_AndSupportsNegativeInput()
        {
            Assert.AreEqual(
                HatchTearSlots.PositionFor(TearA, ExitCenterA, SpawnA, 0),
                HatchTearSlots.PositionFor(TearA, ExitCenterA, SpawnA, HatchTearSlots.SlotCount));
            Assert.AreEqual(
                HatchTearSlots.PositionFor(TearA, ExitCenterA, SpawnA, HatchTearSlots.SlotCount - 1),
                HatchTearSlots.PositionFor(TearA, ExitCenterA, SpawnA, -1));
        }

        [Test]
        public void CrowdTearRange_AllowsTwoExplodersToTearFromTheSpawnPoint()
        {
            // Exploder body scale is 1.5x: collider radius 0.48, so two touching exploders
            // sit about 0.96 apart (far more than the old 0.8 crowd radius / 0.9 reach).
            Assert.GreaterOrEqual(HatchTearSlots.CrowdRadius, 0.96f, "crowd detection must see a second exploder body");
            Assert.GreaterOrEqual(HatchTearSlots.CrowdReachDistance, HatchTearSlots.CrowdRadius, "reach must cover the crowd radius");

            for (int i = 0; i < HatchTearSlots.SlotCount; i++)
            {
                Vector2 slot = HatchTearSlots.PositionFor(TearA, ExitCenterA, SpawnA, i);
                Assert.LessOrEqual(
                    Vector2.Distance(SpawnA, slot),
                    HatchTearSlots.CrowdReachDistance,
                    "slot " + i + " must be reachable while crowded from the spawn point");
            }
        }

        [Test]
        public void CentreSlot_IsTheTearPosition_AndBackSlot_IsAwayFromTheHatch()
        {
            Vector2 centre = HatchTearSlots.PositionFor(TearA, ExitCenterA, SpawnA, 1);
            Assert.AreEqual(TearA, centre);

            Vector2 back = HatchTearSlots.PositionFor(TearA, ExitCenterA, SpawnA, 3);
            Assert.Less(back.x, TearA.x, "west hatch back slot moves further into the pocket");
            Assert.AreEqual(TearA.y, back.y, 0.0001f);
        }
    }
}
