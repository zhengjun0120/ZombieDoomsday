// @trace DR-53 FR-04-03 SYS-04
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;
    using UnityEngine.Rendering.Universal;

    /// <summary>
    /// Short-lived point light used by explosions: flashes to a peak intensity, expands a
    /// little and fades out, then destroys itself. Sits on top of the ambient/player lights,
    /// so the explosion area briefly lights up far brighter than its surroundings.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LightFlashFx : MonoBehaviour
    {
        private Light2D light2d;
        private float peakIntensity;
        private float startOuterRadius;
        private float endOuterRadius;
        private float duration;
        private float elapsed;

        /// <summary>
        /// Spawns a fading point light at <paramref name="position"/>. <paramref name="outerRadius"/>
        /// is the lit radius in world units at spawn; the light grows slightly while fading.
        /// </summary>
        public static void Spawn(Vector2 position, float outerRadius, float peakIntensity, Color color, float duration)
        {
            if (peakIntensity <= 0f || outerRadius <= 0f || duration <= 0f)
            {
                return;
            }

            var go = new GameObject("LightFlashFx");
            go.transform.position = new Vector3(position.x, position.y, 0f);

            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.blendStyleIndex = 0;
            light.color = color;
            light.intensity = peakIntensity;
            light.pointLightInnerRadius = Mathf.Max(0.1f, outerRadius * 0.2f);
            light.pointLightOuterRadius = outerRadius;
            light.falloffIntensity = 0.55f;
            light.shadowsEnabled = false;

            var flash = go.AddComponent<LightFlashFx>();
            flash.light2d = light;
            flash.peakIntensity = peakIntensity;
            flash.startOuterRadius = outerRadius;
            flash.endOuterRadius = outerRadius * 1.18f;
            flash.duration = duration;
            flash.elapsed = 0f;
        }

        private void Update()
        {
            if (light2d == null)
            {
                Destroy(gameObject);
                return;
            }

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float fade = 1f - t;
            fade *= fade;
            light2d.intensity = peakIntensity * fade;
            light2d.pointLightOuterRadius = Mathf.Lerp(startOuterRadius, endOuterRadius, t);
            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }
    }
}
