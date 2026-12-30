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
        public void PaidDoorClosed_UsesUnlockedHatchesUntilNextSnapshot()
        {
            var selector = new MapSpawnSelector();
            var unlocked = new HashSet<string> { "hatch_a_1", "hatch_a_2" };
            var allowed = new[] { "hatch_b_1", "hatch_b_2" };
            selector.BeginRound(Hatches(), unlocked, allowed);
            Assert.AreEqual(2, selector.Count);
            Assert.IsTrue(selector.TryGetNext(out var first));
            Assert.AreEqual("hatch_a_1", first.Id);
            unlocked.Add("hatch_b_1");
            Assert.IsFalse(selector.TryGetById("hatch_b_1", out _));
            selector.BeginRound(Hatches(), unlocked, allowed);
            Assert.AreEqual(1, selector.Count);
            Assert.AreEqual("hatch_b_1", selector.Slots[0].Id);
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

        [Test]
        public void AllowedHatchSelection_NarrowsEligibleHatches_AndStillRespectsUnlock()
        {
            var selector = new MapSpawnSelector();
            var allowed = new[] { "hatch_a_1", "hatch_b_1" };

            selector.BeginRound(Hatches(), new HashSet<string> { "hatch_a_1", "hatch_a_2" }, allowed);

            Assert.AreEqual(1, selector.Count, "hatch_a_1 allowed+unlocked; hatch_b_1 is still locked; a_2 not selected");
            Assert.AreEqual("hatch_a_1", selector.Slots[0].Id);
            Assert.IsTrue(selector.TryGetById("hatch_a_1", out var byId));
            Assert.AreEqual("hatch_a_1", byId.Id);
            Assert.IsFalse(selector.TryGetById("hatch_a_2", out _), "not selected this round");
            Assert.IsFalse(selector.TryGetById("hatch_b_1", out _), "still locked");

            selector.BeginRound(Hatches(), new HashSet<string> { "hatch_a_1", "hatch_a_2" }, new string[0]);
            Assert.AreEqual(2, selector.Count, "empty selection = every unlocked hatch");
        }

        [Test]
        public void TryGetById_DoesNotAdvanceTheRotationCursor()
        {
            var selector = new MapSpawnSelector();
            selector.BeginRound(Hatches(), new HashSet<string> { "hatch_a_1", "hatch_a_2" });

            Assert.IsTrue(selector.TryGetById("hatch_a_2", out var fixedHatch));
            Assert.AreEqual("hatch_a_2", fixedHatch.Id);
            Assert.IsTrue(selector.TryGetNext(out var next));
            Assert.AreEqual("hatch_a_1", next.Id, "round robin still starts from the first slot");
        }
    }
}
