// @trace DR-186 FR-17 SYS-14
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using ZombieDoomsday.Audio;

    public sealed class BgmTrackSelectorTests
    {
        [Test]
        public void InitialState_IsSilence()
        {
            var selector = new BgmTrackSelector();
            Assert.AreEqual(BgmTrack.Silence, selector.Current);
            Assert.IsFalse(selector.BossActive);
        }

        [Test]
        public void IntermissionAndCombat_SwitchBaseTrack()
        {
            var selector = new BgmTrackSelector();
            Assert.AreEqual(BgmTrack.Intermission, selector.OnIntermissionStarted(), "intermission plays break");
            Assert.AreEqual(BgmTrack.Combat, selector.OnRoundStarted(), "starting a round plays fight");
            Assert.AreEqual(BgmTrack.Intermission, selector.OnIntermissionStarted(), "round cleared falls back to break");
        }

        [Test]
        public void BossOverride_KeepsBasePhase_AndFallsBackWhenDefeated()
        {
            var selector = new BgmTrackSelector();
            selector.OnRoundStarted();

            Assert.AreEqual(BgmTrack.Boss, selector.OnBossSpawned(), "boss spawn switches to the boss track");
            Assert.AreEqual(BgmTrack.Boss, selector.OnBossSpawned(), "repeated boss event keeps the boss track");
            Assert.AreEqual(BgmTrack.Combat, selector.OnBossDefeated(), "boss defeated returns to the combat loop");

            selector.OnIntermissionStarted();
            Assert.AreEqual(BgmTrack.Boss, selector.OnBossSpawned(), "a boss spawned during intermission overrides break");
            Assert.AreEqual(BgmTrack.Intermission, selector.OnBossDefeated(), "defeat returns to break in intermission");
        }

        [Test]
        public void RoundStartWhileBossActive_KeepsBossTrack_ThenFallsBackToCombat()
        {
            var selector = new BgmTrackSelector();
            selector.OnIntermissionStarted();
            selector.OnBossSpawned();

            Assert.AreEqual(BgmTrack.Boss, selector.OnRoundStarted(), "starting the next round does not interrupt boss music");
            Assert.AreEqual(BgmTrack.Combat, selector.OnBossDefeated(), "base track was updated to combat meanwhile");
        }

        [Test]
        public void SessionEnded_SilencesAndResetsBossFlag()
        {
            var selector = new BgmTrackSelector();
            selector.OnRoundStarted();
            selector.OnBossSpawned();

            Assert.AreEqual(BgmTrack.Silence, selector.OnSessionEnded());
            Assert.IsFalse(selector.BossActive);
            Assert.AreEqual(BgmTrack.Intermission, selector.OnIntermissionStarted(), "next session starts cleanly in intermission");
        }
    }
}
