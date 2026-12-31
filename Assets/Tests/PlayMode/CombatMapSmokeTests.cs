// @trace SYS-05 SYS-07 SYS-10 SYS-11 SYS-13
namespace ZombieDoomsday.PlayModeTests
{
    using System.Collections;
    using System.Linq;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Gameplay.Map;

    public sealed class CombatMapSmokeTests
    {
        [UnityTest]
        public IEnumerator CombatMap_BindsDoorsHatchesFacilitiesAndBossZone()
        {
            yield return SceneManager.LoadSceneAsync("Combat");
            yield return null;

            var run = CombatDirector.Instance;
            // Door3 is an inactive scene root. MapObjectSystem still registers its fixed-round rule.
            var doors = Object.FindObjectsOfType<DoorView>(true).ToDictionary(d => d.DoorId);
            CollectionAssert.AreEquivalent(new[] { "door1", "door2", "door3" }, doors.Keys);
            foreach (var door in doors.Values)
            {
                Assert.IsFalse(run.IsDoorOpen(door.DoorId));
                Assert.IsTrue(door.BlockingCollider.enabled, door.DoorId);
                if (door.OpeningMode == DoorOpeningMode.Paid)
                    Assert.IsTrue(door.isActiveAndEnabled, door.DoorId);
            }

            Assert.AreEqual(DoorOpeningMode.Paid, doors["door1"].OpeningMode);
            Assert.AreEqual(100, doors["door1"].Price);
            Assert.AreEqual(DoorOpeningMode.Paid, doors["door2"].OpeningMode);
            Assert.AreEqual(500, doors["door2"].Price);
            Assert.AreEqual(DoorOpeningMode.FixedRound, doors["door3"].OpeningMode);
            Assert.AreEqual(6, doors["door3"].OpenRound);
            Assert.AreEqual(InteractionPromptKind.None, doors["door3"].GetPrompt().Kind);

            var hatches = Object.FindObjectsOfType<SpawnHatchView>().ToDictionary(h => h.HatchId);
            CollectionAssert.AreEquivalent(new[] { "hatch_a_1", "hatch_a_2", "hatch_b_1", "hatch_c_1" }, hatches.Keys);
            Assert.IsNull(hatches["hatch_a_1"].LinkedDoor);
            Assert.IsNull(hatches["hatch_a_2"].LinkedDoor);
            Assert.AreSame(doors["door1"], hatches["hatch_b_1"].LinkedDoor);
            Assert.AreSame(doors["door2"], hatches["hatch_c_1"].LinkedDoor);
            foreach (var hatch in hatches.Values)
            {
                Assert.IsNotNull(hatch.SpawnPoint, hatch.HatchId);
                Assert.IsTrue(hatch.BlockerCollider.enabled, hatch.HatchId);
                Assert.IsFalse(hatch.BlockerCollider.isTrigger, hatch.HatchId);
            }

            var drinks = Object.FindObjectsOfType<DrinkMachineView>();
            CollectionAssert.AreEquivalent(new[] { "DrinkMachine_Health", "DrinkMachine_Reload",
                "DrinkMachine_FireRate", "DrinkMachine_MoveSpeed", "DrinkMachine_Damage" }, drinks.Select(d => d.name));
            foreach (var drink in drinks)
                Assert.AreNotEqual(InteractionPromptKind.None, drink.GetPrompt().Kind, drink.name);
            Assert.AreNotEqual(InteractionPromptKind.None, Object.FindObjectOfType<UpgradeStationView>().GetPrompt().Kind);
            // The current map keeps the mystery box disabled. It must not intercept E.
            var box = Object.FindObjectsOfType<MysteryBoxView>(true).Single();
            var interactions = Object.FindObjectOfType<InteractionController>();
            interactions.Tick(box.Position, false, false, 0, false);
            Assert.AreEqual(box.isActiveAndEnabled, interactions.CurrentTarget == box);

            var zone = Object.FindObjectsOfType<BossSpawnZoneView>().Single();
            Assert.AreEqual("zombie.boss", zone.BossTypeId);
            Rect area;
            Assert.IsTrue(zone.TryGetArea(out area));
            Assert.IsFalse(area.Contains(run.PlayerPosition));
            Assert.IsTrue(zone.TryGetBarrierArea(out _));
        }
    }
}
