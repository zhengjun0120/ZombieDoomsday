// @trace FR-13-01 FR-13-02 SYS-14 (UI system)
namespace ZombieDoomsday.UI
{
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>
    /// Health bar view built on a pure HealthBarAnimator. Renders three layers:
    ///   fill (Image filled horizontally, displayed fill with smooth shrink/grow),
    ///   hit flash overlay (red, alpha from animator.HitFlash),
    ///   heal glow overlay (green, pulsing alpha from animator.HealGlow).
    /// The HUD only calls SetHealth / PlayHitFlash / PlayHealGlow; animation timing lives in
    /// HealthBarAnimator, so future effects (particles, outlines, audio) can subscribe around
    /// the same triggers without touching the bar layout.
    /// </summary>
    public sealed class HealthBarView : MonoBehaviour
    {
        public static readonly Color NormalFillColor = new Color(0.36f, 0.83f, 0.45f, 1f);
        public static readonly Color HitFlashColor = new Color(0.95f, 0.16f, 0.16f, 1f);
        public static readonly Color HealGlowColor = new Color(0.45f, 1f, 0.55f, 1f);

        private const float HitFlashAlpha = 0.85f;
        private const float HealGlowAlpha = 0.55f;

        private readonly HealthBarAnimator animator = new HealthBarAnimator();
        private Image fillImage;
        private Image hitOverlay;
        private Image healOverlay;

        public HealthBarAnimator Animator => animator;
        public float DisplayedFill => animator.DisplayedFill;
        public float TargetFill => animator.TargetFill;
        public float HitFlash => animator.HitFlash;
        public float HealGlow => animator.HealGlow;

        public void Configure(Image fill, Image hitFlash, Image healGlow)
        {
            fillImage = fill;
            hitOverlay = hitFlash;
            healOverlay = healGlow;
            ApplyVisuals();
        }

        public void SetHealth(float current, float max, bool instant = false)
        {
            animator.SetHealth(current, max, instant);
            ApplyVisuals();
        }

        public void PlayHitFlash()
        {
            animator.PlayHitFlash();
            ApplyVisuals();
        }

        public void PlayHealGlow()
        {
            animator.PlayHealGlow();
            ApplyVisuals();
        }

        public void ResetEffects()
        {
            animator.ResetEffects();
            ApplyVisuals();
        }

        private void Update()
        {
            if (!animator.Initialized)
            {
                return;
            }

            animator.Tick(Time.unscaledDeltaTime);
            ApplyVisuals();
        }

        private void ApplyVisuals()
        {
            if (fillImage != null)
            {
                fillImage.fillAmount = animator.DisplayedFill;
                fillImage.color = NormalFillColor;
            }

            if (hitOverlay != null)
            {
                Color hit = HitFlashColor;
                hit.a = HitFlashAlpha * animator.HitFlash;
                hitOverlay.color = hit;
                hitOverlay.enabled = animator.HitFlash > 0.001f;
            }

            if (healOverlay != null)
            {
                float pulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 18f);
                Color heal = HealGlowColor;
                heal.a = HealGlowAlpha * animator.HealGlow * pulse;
                healOverlay.color = heal;
                healOverlay.enabled = animator.HealGlow > 0.001f;
            }
        }
    }
}
