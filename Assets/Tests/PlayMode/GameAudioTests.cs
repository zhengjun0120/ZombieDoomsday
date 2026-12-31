namespace ZombieDoomsday.PlayModeTests
{
    using System.Collections;
    using System.Linq;
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using UnityEngine.TestTools;
    using ZombieDoomsday.Audio;
    using ZombieDoomsday.Boot;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Drops;
    using ZombieDoomsday.Gameplay.Zombies;

    public sealed class GameAudioTests
    {
        [UnityTest]
        public IEnumerator Menu_ClickSurvivesPageChange()
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            yield return null;
            Assert.AreEqual(1, Object.FindObjectsOfType<AudioListener>().Length);
            GameObject.Find("controls").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Assert.IsTrue(Camera.main.GetComponents<AudioSource>().Any(s =>
                s.isPlaying && s.clip != null && s.clip.name == "Click"));
        }

        [UnityTest]
        public IEnumerator CombatCues_LoadAndReset_AmmoKeepsItsOwnSound()
        {
            yield return SceneManager.LoadSceneAsync("Combat");
            yield return null;
            var root = CompositionRoot.Instance;
            Assert.AreEqual(1, Object.FindObjectsOfType<AudioListener>().Length);
            Assert.AreEqual(MasterVolume.Percent / 100f, AudioListener.volume, 0.001f);
            var sources = GameObject.Find("Combat sounds").GetComponents<AudioSource>();
            Assert.IsTrue(sources.All(s => s.clip != null && !s.playOnAwake && !s.isPlaying));
            var cues = sources.ToDictionary(s => s.clip.name);
            root.Bus.Publish(new DropPickedUp(DropKind.AmmoRefill, Vector2.zero));
            Assert.IsFalse(cues["Pickup"].isPlaying);
            root.Bus.Publish(new DropPickedUp(DropKind.DoubleDamage, Vector2.zero));
            Assert.IsTrue(cues["Pickup"].isPlaying);
            root.Bus.Publish(new BossSpawned("zombie.boss", Vector2.zero));
            Assert.IsTrue(cues["Roar"].isPlaying);
            root.Session.PauseSession();
            Assert.IsFalse(cues["Roar"].isPlaying);
            yield return null;
            root.Session.RestartSession();
            Assert.IsFalse(sources.Any(s => s.isPlaying));
        }

        [UnityTest]
        public IEnumerator MutantSpit_PlaysOnlyWhenFiring_WithoutBossCue()
        {
            yield return SceneManager.LoadSceneAsync("Combat");
            yield return null;
            var run = CombatDirector.Instance;
            Assert.IsTrue(run.RequestStartNextRound());
            float deadline = Time.realtimeSinceStartup + 10f;
            while (run.ActiveZombieCount == 0 && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsNotEmpty(run.ActiveZombies);
            var zombie = run.ActiveZombies[0];
            var player = Object.FindObjectOfType<PlayerView>();
            var definition = Resources.FindObjectsOfTypeAll<RangedZombieConfigAsset>()
                .First(c => c.ConfigId == "zombie.mutant").ToDefinition();
            var cues = GameObject.Find("Combat sounds").GetComponents<AudioSource>().ToDictionary(s => s.clip.name);
            var attack = new RangedZombieMechanic();
            var runtime = new ZombieRuntime(definition, 1f, 1f);
            int shots = 0;
            void Place(float distance)
            {
                zombie.Deactivate();
                Vector2 position = player.Position + Vector2.right * distance;
                zombie.Activate(definition, 1f, 1f, position, position, null, null, 1, "", 0,
                    player, CompositionRoot.Instance.Clock, null, null, (p, d, s, damage, life) => shots++);
            }

            Place(definition.AttackRange + 1f);
            Assert.IsFalse(attack.TryAttack(definition, runtime, zombie));
            Assert.IsFalse(cues["AcidSpit"].isPlaying);
            Place(definition.AttackRange * 0.5f);
            Assert.IsTrue(attack.TryAttack(definition, runtime, zombie));
            Assert.IsTrue(cues["AcidSpit"].isPlaying);
            Assert.IsFalse(cues["Spit"].isPlaying);
            cues["AcidSpit"].Stop();
            Assert.IsFalse(attack.TryAttack(definition, runtime, zombie));
            Assert.AreEqual(1, shots);
            Assert.IsFalse(cues["AcidSpit"].isPlaying);
        }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        [UnityTest]
        public IEnumerator Wwise_OneDelayedCasingPerShot_AndRestartCancelsPendingDrops()
        {
            yield return SceneManager.LoadSceneAsync("Combat");
            yield return null;
            var root = CompositionRoot.Instance;
            Assert.IsTrue(AkSoundEngine.IsInitialized());
            root.Bus.Publish(new WeaponFired("weapon.pistol", "手枪"));
            root.Bus.Publish(new WeaponFired("weapon.rifle", "MK18"));
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(1, Playing(root, "Play_Pistol_Fire"));
            Assert.AreEqual(1, Playing(root, "Play_Rifle_Fire"));
            Assert.AreEqual(0, Playing(root, "Play_Pistol_Shell_Drop"));
            Assert.AreEqual(0, Playing(root, "Play_Rifle_Shell_Drop"));
            root.Bus.Publish(new WeaponFired("weapon.rifle", "MK18"));
            yield return new WaitForSeconds(0.58f);
            Assert.AreEqual(1, Playing(root, "Play_Pistol_Shell_Drop"));
            var brass = root.transform.Find("MK18 brass");
            Assert.IsNotNull(brass);
            Assert.AreEqual(0, Playing(root, "Play_Rifle_Shell_Drop"));
            Assert.AreEqual(2, Playing(brass, "Play_Rifle_Shell_Drop"));
            var listener = Camera.main.gameObject;
            Assert.AreEqual(AKRESULT.AK_Success,
                AkSoundEngine.GetGameObjectDryLevelValue(brass.gameObject, listener, out float brassGain));
            Assert.AreEqual(0.708f, brassGain, 0.001f);
            Assert.AreEqual(AKRESULT.AK_Success,
                AkSoundEngine.GetGameObjectDryLevelValue(root.gameObject, listener, out float sharedGain));
            Assert.AreEqual(1f, sharedGain, 0.001f);
            root.Bus.Publish(new WeaponFired("weapon.pistol", "手枪"));
            root.Session.RestartSession();
            yield return new WaitForSeconds(0.65f);
            Assert.AreEqual(0, Playing(root, "Play_Pistol_Shell_Drop"));
        }

        private static int Playing(Component emitter, string name)
        {
            uint count = 32;
            var ids = new uint[count];
            AkSoundEngine.GetPlayingIDsFromGameObject(emitter.gameObject, ref count, ids);
            uint expected = AkSoundEngine.GetIDFromString(name);
            return ids.Take((int)count).Count(id => AkSoundEngine.GetEventIDFromPlayingID(id) == expected);
        }
#endif
    }
}
