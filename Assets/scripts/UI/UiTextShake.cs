// @trace FR-13-02 SYS-14 (UI system)
namespace ZombieDoomsday.UI
{
    using UnityEngine;

    /// <summary>
    /// Deterministic shake curve for UI texts (score/gold gain feedback). Returns the offset
    /// from the resting anchored position for a given elapsed time; decays to zero at the end
    /// of the duration and returns zero outside [0, duration). Pure math, no Random state, so
    /// multiple texts can shake independently and tests stay deterministic.
    /// </summary>
    public static class UiTextShake
    {
        public const float DefaultDuration = 0.24f;
        public const float DefaultAmplitude = 10f;
        private const float DefaultFrequency = 52f;

        public static Vector2 Offset(float elapsed, float duration, float amplitude, float frequency = DefaultFrequency)
        {
            if (elapsed <= 0f || elapsed >= duration || duration <= 0f || amplitude <= 0f)
            {
                return Vector2.zero;
            }

            float decay = 1f - elapsed / duration;
            float phase = elapsed * frequency;
            return new Vector2(
                Mathf.Sin(phase) * amplitude * decay,
                Mathf.Cos(phase * 1.3f) * amplitude * 0.45f * decay);
        }
    }
}
