// @trace DR-27 DR-186 FR-17 SYS-14
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;
    using UnityEngine.Rendering.Universal;

    /// <summary>
    /// Scene lighting rig installed once when the combat scene starts: a soft cool global
    /// light keeps the whole map slightly dark while a warmer point light parented to the
    /// player brightens the area around them. Bullets and explosions add transient point
    /// lights on top of this rig (see <see cref="BulletView"/> and <see cref="LightFlashFx"/>).
    /// All scene sprites/tilemaps already use URP Sprite-Lit-Default materials, so these
    /// Light2D components light them directly without touching any renderer material.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CombatLightingRig : MonoBehaviour
    {
        [SerializeField] private float ambientIntensity = 0.58f;
        [SerializeField] private Color ambientColor = new Color(0.74f, 0.8f, 1f, 1f);
        [SerializeField] private float playerLightIntensity = 1.1f;
        [SerializeField] private float playerLightInnerRadius = 1.2f;
        [SerializeField] private float playerLightOuterRadius = 5.5f;
        [SerializeField] private float playerLightFalloff = 0.62f;
        [SerializeField] private Color playerLightColor = new Color(1f, 0.93f, 0.82f, 1f);

        private Light2D globalLight;
        private Light2D playerLight;

        public Light2D GlobalLight => globalLight;
        public Light2D PlayerLight => playerLight;
        public float AmbientIntensity => ambientIntensity;
        public float PlayerLightIntensity => playerLightIntensity;

        /// <summary>
        /// Creates the lighting rig under <paramref name="parent"/>. The player light is
        /// parented to <paramref name="player"/> so it follows the player automatically.
        /// </summary>
        public static CombatLightingRig Install(Transform parent, Transform player)
        {
            var go = new GameObject("CombatLighting");
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            var rig = go.AddComponent<CombatLightingRig>();
            rig.Build(player);
            return rig;
        }

        private void Build(Transform player)
        {
            var globalGo = new GameObject("AmbientLight");
            globalGo.transform.SetParent(transform, false);
            globalLight = globalGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.blendStyleIndex = 0;
            globalLight.color = ambientColor;
            globalLight.intensity = ambientIntensity;

            var playerLightGo = new GameObject("PlayerAuraLight");
            if (player != null)
            {
                playerLightGo.transform.SetParent(player, false);
                playerLightGo.transform.localPosition = Vector3.zero;
            }
            else
            {
                playerLightGo.transform.SetParent(transform, false);
            }

            playerLight = playerLightGo.AddComponent<Light2D>();
            playerLight.lightType = Light2D.LightType.Point;
            playerLight.blendStyleIndex = 0;
            playerLight.color = playerLightColor;
            playerLight.intensity = playerLightIntensity;
            playerLight.pointLightInnerRadius = playerLightInnerRadius;
            playerLight.pointLightOuterRadius = playerLightOuterRadius;
            playerLight.falloffIntensity = playerLightFalloff;
            playerLight.shadowsEnabled = false;
        }
    }
}
