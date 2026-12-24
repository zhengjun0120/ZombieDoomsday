// @trace DR-107 DR-121 FR-05-03 FR-05-04 SYS-05 SYS-07
namespace ZombieDoomsday.EditModeTests
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Map;

    public sealed class MapSpawnSelectorTests
    {
        private static HatchDefinition Hatch(string id, string unlockedByDoorId = "")
        {
            return new HatchDefinition(id, unlockedByDoorId, new Vector2Int(0, 0), Vector2.zero, Vector2.zero, 6, 2f, 1f, 10, 1.7f);
        }

        private static HatchDefinition[] Hatches()
        {
            return new[]
            {
                Hatch("hatch_a_1"),
                Hatch("hatch_a_2"),
                Hatch("hatch_b_1", "door_a_b")
            };
        }

        [Test]
        public void OnlyUnlockedHatches_AreEligible()
        {
            var selector = new MapSpawnSelector();
            selector.BeginRound(Hatches(), new HashSet<string> { "hatch_a_1", "hatch_a_2" });

            Assert.AreEqual(2, selector.Count);
            Assert.AreEqual("hatch_a_1", selector.Slots[0].Id);
            Assert.AreEqual("hatch_a_2", selector.Slots[1].Id);
        }

        [Test]
        public void RoundRobin_CyclesThroughEligibleHatches()
        {
            var selector = new MapSpawnSelector();
            selector.BeginRound(Hatches(), new HashSet<string> { "hatch_a_1", "hatch_a_2" });

            Assert.IsTrue(selector.TryGetNext(out var first));
            Assert.IsTrue(selector.TryGetNext(out var second));
            Assert.IsTrue(selector.TryGetNext(out var third));
            Assert.AreEqual("hatch_a_1", first.Id);
            Assert.AreEqual("hatch_a_2", second.Id);
            Assert.AreEqual("hatch_a_1", third.Id, "wraps around");
        }

        [Test]
        public void UnlockingHatch_MidRound_DoesNotAffectSnapshot_UntilNextBeginRound()
        {
            var unlocked = new HashSet<string> { "hatch_a_1", "hatch_a_2" };
            var selector = new MapSpawnSelector();
            selector.BeginRound(Hatches(), unlocked);
            Assert.AreEqual(2, selector.Count);

            unlocked.Add("hatch_b_1"); // door opened mid-round
            Assert.AreEqual(2, selector.Count, "snapshot unchanged until next round");

            selector.BeginRound(Hatches(), unlocked);
            Assert.AreEqual(3, selector.Count, "next round includes the newly unlocked hatch");
            selector.TryGetNext(out _);
            selector.TryGetNext(out _);
            selector.TryGetNext(out var third);
            Assert.AreEqual("hatch_b_1", third.Id);
        }

        [Test]
        public void NoUnlockedHatches_YieldsNothing()
        {
            var selector = new MapSpawnSelector();
            selector.BeginRound(Hatches(), new HashSet<string>());

            Assert.AreEqual(0, selector.Count);
            Assert.IsFalse(selector.TryGetNext(out _));
        }

        [Test]
        public void Clear_EmptiesSlots()
        {
            var selector = new MapSpawnSelector();
            selector.BeginRound(Hatches(), new HashSet<string> { "hatch_a_1" });
            selector.Clear();

            Assert.AreEqual(0, selector.Count);
            Assert.IsFalse(selector.TryGetNext(out _));
        }
    }
}
