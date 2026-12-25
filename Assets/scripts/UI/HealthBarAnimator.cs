// @trace FR-13-01 FR-13-02 SYS-14 (UI system)
namespace ZombieDoomsday.UI
{
    using UnityEngine;

    /// <summary>
    /// Pure presentation state for the HUD health bar (no MonoBehaviour, unit-testable).
    /// Pipeline for one frame:
    ///   SetHealth(current, max) -> TargetFill + (first call / instant) DisplayedFill
    ///   PlayHitFlash() / PlayHealGlow() -> overlay intensities (0..1)
    ///   Tick(deltaTime) -> DisplayedFill moves towards TargetFill, flash/glow decay to 0.
    /// This is the single place defining change animation (bar shrink/grow) and the timing
    /// windows for the red hit flash and green heal glow; the view only renders these fields.
    /// </summary>
    public sealed class HealthBarAnimator
    {
        public const float DefaultFillSpeed = 2.5f;
        public const float DefaultHitFlashSeconds = 0.28f;
        public const float DefaultHealGlowSeconds = 0.7f;

        /// <summary>Target fill in 0..1 (current health / max health).</summary>
        public float TargetFill { get; private set; }

        /// <summary>Smoothed fill in 0..1 rendered by the bar.</summary>
        public float DisplayedFill { get; private set; }

        /// <summary>Red hit-flash intensity in 0..1.</summary>
        public float HitFlash { get; private set; }

        /// <summary>Green heal-glow intensity in 0..1.</summary>
        public float HealGlow { get; private set; }

        /// <summary>False until the first SetHealth (the first call snaps without animation).</summary>
        public bool Initialized { get; private set; }

        /// <summary>Fill units per second (1 = a full bar in 1 second).</summary>
        public float FillSpeed { get; set; }

        public float HitFlashSeconds { get; set; }
        public float HealGlowSeconds { get; set; }

        public HealthBarAnimator(
            float fillSpeed = DefaultFillSpeed,
            float hitFlashSeconds = DefaultHitFlashSeconds,
            float healGlowSeconds = DefaultHealGlowSeconds)
        {
            FillSpeed = fillSpeed > 0f ? fillSpeed : DefaultFillSpeed;
            HitFlashSeconds = hitFlashSeconds > 0f ? hitFlashSeconds : DefaultHitFlashSeconds;
            HealGlowSeconds = healGlowSeconds > 0f ? healGlowSeconds : DefaultHealGlowSeconds;
        }

        public void SetHealth(float current, float max, bool instant = false)
        {
            TargetFill = max <= 0f ? 0f : Mathf.Clamp01(current / max);
            if (!Initialized || instant)
            {
                DisplayedFill = TargetFill;
                Initialized = true;
            }
        }

        public void PlayHitFlash(float strength = 1f)
        {
            HitFlash = Mathf.Max(HitFlash, Mathf.Clamp01(strength));
        }

        public void PlayHealGlow(float strength = 1f)
        {
            HealGlow = Mathf.Max(HealGlow, Mathf.Clamp01(strength));
        }

        public void ResetEffects()
        {
            HitFlash = 0f;
            HealGlow = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            DisplayedFill = Mathf.MoveTowards(DisplayedFill, TargetFill, FillSpeed * deltaTime);
            if (HitFlash > 0f)
            {
                HitFlash = Mathf.Max(0f, HitFlash - deltaTime / HitFlashSeconds);
            }

            if (HealGlow > 0f)
            {
                HealGlow = Mathf.Max(0f, HealGlow - deltaTime / HealGlowSeconds);
            }
        }
    }
}
