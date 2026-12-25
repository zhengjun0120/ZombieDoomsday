// @trace SYS-05 SYS-07 SYS-10 SYS-11 SYS-13
namespace ZombieDoomsday.PlayModeTests
{
    using System.Collections;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Interaction;
    using ZombieDoomsday.Session;

    public sealed class AreaDSmokeTests
    {
        private const string SceneName = "Combat";

        private static bool CombatSceneInBuildSettings()
        {
#if UNITY_EDITOR
            foreach (var scene in UnityEditor.EditorBuildSettings.scenes)
            {
                if (scene.path != null && scene.path.EndsWith("Combat.unity"))
                {
                    return true;
                }
            }

            return false;
#else
            return false;
#endif
        }

        private static DoorView FindDoor(string id)
        {
            foreach (DoorView door in Object.FindObjectsOfType<DoorView>())
            {
                if (door != null && door.DoorId == id)
                {
                    return door;
                }
            }

            return null;
        }

        private static SpawnHatchView FindHatch(string id)
        {
            foreach (SpawnHatchView hatch in Object.FindObjectsOfType<SpawnHatchView>())
            {
                if (hatch != null && hatch.HatchId == id)
                {
                    return hatch;
                }
            }

            return null;
        }

        [UnityTest]
        public IEnumerator AreaD_TwoZones_Smoke()
        {
            if (!CombatSceneInBuildSettings())
            {
                Assert.Ignore("Combat scene not generated yet; run menu ZombieDoomsday/Combat/Generate Combat Scene And Configs first");
            }

            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;

            var root = CompositionRoot.Instance;
            Assert.IsNotNull(root, "composition root must exist in Combat scene");
            var director = CombatDirector.Instance;
            Assert.IsNotNull(director, "CombatDirector must exist in Combat scene");
            Assert.AreEqual(SessionPhase.Running, root.Session.CurrentPhase);

            Assert.IsNotNull(GameObject.Find("AreaD1"), "large Area D1 root must exist");
            Assert.IsNotNull(GameObject.Find("AreaD2"), "small Area D2 root must exist");

            DoorView door3 = FindDoor("door3");
            DoorView door4 = FindDoor("door4");
            Assert.IsNotNull(door3, "Area D1 must have Door3");
            Assert.IsNotNull(door4, "Area D2 must have Door4");
            Assert.AreEqual(4, door3.OpenRound, "Door3 opens at round 4");
            Assert.AreEqual(5, door4.OpenRound, "Door4 opens at round 5");
            Assert.IsFalse(director.IsDoorOpen("door3"), "Door3 starts closed");
            Assert.IsFalse(director.IsDoorOpen("door4"), "Door4 starts closed");

            SpawnHatchView hatchD1 = FindHatch("hatch_d_1");
            SpawnHatchView hatchD2 = FindHatch("hatch_d_2");
            SpawnHatchView hatchD21 = FindHatch("hatch_d2_1");
            SpawnHatchView hatchD22 = FindHatch("hatch_d2_2");
            Assert.IsNotNull(hatchD1, "Area D1 must have hatch_d_1");
            Assert.IsNotNull(hatchD2, "Area D1 must have hatch_d_2");
            Assert.IsNotNull(hatchD21, "Area D2 must have hatch_d2_1");
            Assert.IsNotNull(hatchD22, "Area D2 must have hatch_d2_2");
            Assert.AreEqual(door3, hatchD1.LinkedDoor, "hatch_d_1 is linked to Door3");
            Assert.AreEqual(door3, hatchD2.LinkedDoor, "hatch_d_2 is linked to Door3");
            Assert.AreEqual(door4, hatchD21.LinkedDoor, "hatch_d2_1 is linked to Door4");
            Assert.AreEqual(door4, hatchD22.LinkedDoor, "hatch_d2_2 is linked to Door4");
            Assert.IsFalse(director.IsHatchUnlocked("hatch_d_1"), "hatch_d_1 waits for Door3");
            Assert.IsFalse(director.IsHatchUnlocked("hatch_d2_1"), "hatch_d2_1 waits for Door4");

            int d1Drinks = 0;
            int d2Drinks = 0;
            foreach (DrinkMachineView view in Object.FindObjectsOfType<DrinkMachineView>())
            {
                if (view == null)
                {
                    continue;
                }

                if (view.name.StartsWith("AreaD1_"))
                {
                    d1Drinks++;
                    Assert.AreNotEqual(InteractionPromptKind.None, view.GetPrompt().Kind, view.name + " must be bound to its drink logic");
                }
                else if (view.name.StartsWith("AreaD2_"))
                {
                    d2Drinks++;
                    Assert.AreNotEqual(InteractionPromptKind.None, view.GetPrompt().Kind, view.name + " must be bound to its drink logic");
                }
            }

            Assert.AreEqual(3, d1Drinks, "Area D1 must expose Health, Reload and Damage drinks");
            Assert.AreEqual(2, d2Drinks, "Area D2 must expose FireRate and MoveSpeed drinks");

            UpgradeStationView upgradeD1 = GameObject.Find("AreaD1_UpgradeStation")?.GetComponent<UpgradeStationView>();
            MysteryBoxView mysteryD2 = GameObject.Find("AreaD2_MysteryBox")?.GetComponent<MysteryBoxView>();
            Assert.IsNotNull(upgradeD1, "AreaD1_UpgradeStation must exist");
            Assert.IsNotNull(mysteryD2, "AreaD2_MysteryBox must exist");
            Assert.AreNotEqual(InteractionPromptKind.None, upgradeD1.GetPrompt().Kind, "Area D1 upgrade station must be bound");
            Assert.AreNotEqual(InteractionPromptKind.None, mysteryD2.GetPrompt().Kind, "Area D2 mystery box must be bound");
        }
    }
}
