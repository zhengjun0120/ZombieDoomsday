// @trace DR-53 DR-57 FR-04-03 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    using UnityEngine;

    /// <summary>
    /// Pure area-damage rule for exploder zombies: constant damage inside a circular radius.
    /// No wall occlusion and no falloff; 0 radius or 0 damage disables the explosion.
    /// </summary>
    public static class ZombieExplosionRules
    {
        public static bool TryGetPlayerDamage(
            float explosionRadius,
            float explosionDamage,
            Vector2 explosionPosition,
            Vector2 playerPosition,
            out float damage)
        {
            damage = 0f;
            if (explosionRadius <= 0f || explosionDamage <= 0f)
            {
                return false;
            }

            float dx = playerPosition.x - explosionPosition.x;
            float dy = playerPosition.y - explosionPosition.y;
            if (dx * dx + dy * dy > explosionRadius * explosionRadius)
            {
                return false;
            }

            damage = explosionDamage;
            return true;
        }
    }
}
