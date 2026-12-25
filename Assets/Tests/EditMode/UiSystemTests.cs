// @trace FR-13-01 FR-13-02 SYS-14 (UI system tests)
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.UI;

    public sealed class UiSystemTests
    {
        [Test]
        public void HealthBarAnimator_FirstSetSnaps_ThenAnimatesTowardsTarget()
        {
            var animator = new HealthBarAnimator(fillSpeed: 2f);
            animator.SetHealth(100f, 100f);
            Assert.IsTrue(animator.Initialized);
            Assert.AreEqual(1f, animator.DisplayedFill, 0.0001f, "first set snaps without animation");

            animator.SetHealth(50f, 100f);
            Assert.AreEqual(0.5f, animator.TargetFill, 0.0001f);
            Assert.AreEqual(1f, animator.DisplayedFill, 0.0001f, "target changes only clear the displayed value via Tick");

            animator.Tick(0.1f);
            Assert.AreEqual(0.8f, animator.DisplayedFill, 0.0001f, "2 fill units/s for 0.1s moves 0.2");
            animator.Tick(10f);
            Assert.AreEqual(0.5f, animator.DisplayedFill, 0.0001f, "clamps at the target");
        }

        [Test]
        public void HealthBarAnimator_InstantSet_SkipsAnimation()
        {
            var animator = new HealthBarAnimator();
            animator.SetHealth(100f, 100f);
            animator.SetHealth(25f, 100f, instant: true);
            Assert.AreEqual(0.25f, animator.DisplayedFill, 0.0001f);
            Assert.AreEqual(0.25f, animator.TargetFill, 0.0001f);
        }

        [Test]
        public void HealthBarAnimator_HitFlashAndHealGlow_DecayToZero()
        {
            var animator = new HealthBarAnimator(hitFlashSeconds: 0.4f, healGlowSeconds: 1f);
            animator.PlayHitFlash();
            animator.PlayHealGlow();
            Assert.AreEqual(1f, animator.HitFlash, 0.0001f);
            Assert.AreEqual(1f, animator.HealGlow, 0.0001f);

            animator.Tick(0.2f);
            Assert.AreEqual(0.5f, animator.HitFlash, 0.0001f);
            Assert.AreEqual(0.8f, animator.HealGlow, 0.0001f);

            animator.Tick(2f);
            Assert.AreEqual(0f, animator.HitFlash, 0.0001f);
            Assert.AreEqual(0f, animator.HealGlow, 0.0001f);
        }

        [Test]
        public void HealthBarAnimator_ZeroMaxHealth_SetsEmptyFill()
        {
            var animator = new HealthBarAnimator();
            animator.SetHealth(10f, 0f);
            Assert.AreEqual(0f, animator.TargetFill, 0.0001f);
            Assert.AreEqual(0f, animator.DisplayedFill, 0.0001f);
        }

        [Test]
        public void UiTextShake_IsZeroOutsideWindow_AndDecaysInside()
        {
            Assert.AreEqual(Vector2.zero, UiTextShake.Offset(0f, 0.24f, 10f), "starts at rest");
            Assert.AreEqual(Vector2.zero, UiTextShake.Offset(0.24f, 0.24f, 10f), "ends at rest");
            Assert.AreEqual(Vector2.zero, UiTextShake.Offset(-1f, 0.24f, 10f));
            Assert.AreEqual(Vector2.zero, UiTextShake.Offset(0.1f, 0f, 10f));
            Assert.AreEqual(Vector2.zero, UiTextShake.Offset(0.1f, 0.24f, 0f));

            Vector2 early = UiTextShake.Offset(0.03f, 0.24f, 10f);
            Vector2 late = UiTextShake.Offset(0.22f, 0.24f, 10f);
            Assert.Greater(early.sqrMagnitude, 0f, "shakes inside the window");
            Assert.Less(early.magnitude, 11f, "amplitude stays close to the configured amplitude");
            Assert.Less(late.magnitude, early.magnitude, "offset decays towards the end of the window");
        }

        [Test]
        public void UiTextShake_IsDeterministicForSameInput()
        {
            Vector2 a = UiTextShake.Offset(0.05f, 0.24f, 10f);
            Vector2 b = UiTextShake.Offset(0.05f, 0.24f, 10f);
            Assert.AreEqual(a, b);
        }
    }
}
