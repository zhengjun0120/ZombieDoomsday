// @trace DR-53 DR-57 FR-04-03 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    using UnityEngine;

    /// <summary>
    /// Boss zombie kind: melee numbers for its default state plus three skill groups whose
    /// numbers are all tunable in the Inspector:
    /// 1) Ranged mode - switches to ranged attacks for a duration (duration, cooldown, range,
    ///    damage, shot interval, projectile speed/lifetime);
    /// 2) Dash - dashes toward the player until hitting a wall, damaging the player on
    ///    contact (speed, damage, cooldown, trigger range, max duration);
    /// 3) Explode - stands still for a charge time and then explodes (charge time, radius,
    ///    damage, cooldown, trigger range).
    /// The behaviour itself lives in <see cref="BossZombieSkills"/> + <see cref="BossZombieMechanic"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Zombie Config/Boss Zombie", fileName = "ZombieBossConfig")]
    public sealed class BossZombieConfigAsset : ZombieConfigAsset
    {
        [Header("Melee (default state)")]
        [Tooltip("Damage dealt by the normal close-range hit when no skill is active.")]
        [SerializeField] private float attackDamage = 20f;
        [SerializeField] private float attackRange = 1f;
        [SerializeField] private float attackIntervalSeconds = 1.2f;

        [Header("Body")]
        [Tooltip("Body size multiplier relative to a normal zombie. Applies to the visual and collider radius.")]
        [SerializeField] private float bodyScale = 2.2f;

        [Header("Skill 1: Ranged Mode")]
        [Tooltip("How long the boss stays in ranged mode once the skill starts (seconds).")]
        [SerializeField] private float rangedDuration = 3.5f;
        [Tooltip("Seconds between the end of one ranged mode and the next ranged cast.")]
        [SerializeField] private float rangedCooldown = 8f;
        [Tooltip("Maximum shooting distance in ranged mode.")]
        [SerializeField] private float rangedAttackRange = 9f;
        [Tooltip("Damage dealt by one boss projectile hit.")]
        [SerializeField] private float rangedDamage = 14f;
        [Tooltip("Seconds between shots while in ranged mode.")]
        [SerializeField] private float rangedAttackInterval = 0.8f;
        [SerializeField] private float rangedProjectileSpeed = 9f;
        [Tooltip("Projectile despawns after this many seconds.")]
        [SerializeField] private float rangedProjectileLifetime = 3f;

        [Header("Skill 2: Dash")]
        [Tooltip("Dash speed in world units per second.")]
        [SerializeField] private float dashSpeed = 10f;
        [Tooltip("Damage dealt to the player when the dash touches them (once per dash).")]
        [SerializeField] private float dashDamage = 25f;
        [Tooltip("Seconds between the end of one dash and the next dash cast.")]
        [SerializeField] private float dashCooldown = 7f;
        [Tooltip("The boss starts a dash when the player is closer than this.")]
        [SerializeField] private float dashTriggerRange = 9f;
        [Tooltip("Safety cap: a dash that never hits a wall stops after this many seconds.")]
        [SerializeField] private float dashMaxDuration = 3f;

        [Header("Skill 3: Explode")]
        [Tooltip("Seconds the boss stands still before the explosion goes off.")]
        [SerializeField] private float explodeChargeSeconds = 2f;
        [Tooltip("Explosion radius in world units.")]
        [SerializeField] private float explodeRadius = 3.5f;
        [Tooltip("Area damage dealt to the player inside the explosion radius.")]
        [SerializeField] private float explodeDamage = 45f;
        [Tooltip("Seconds between one explosion and the next explode cast.")]
        [SerializeField] private float explodeCooldown = 12f;
        [Tooltip("The boss starts charging an explosion when the player is closer than this.")]
        [SerializeField] private float explodeTriggerRange = 5f;

        public override ZombieMechanicKind MechanicKind => ZombieMechanicKind.Boss;

        public override ZombieDefinition ToDefinition()
        {
            return BuildDefinition(
                ZombieMechanicKind.Boss,
                attackDamage,
                attackRange,
                attackIntervalSeconds,
                0f,
                0f,
                0f,
                bodyScale,
                0f,
                0f,
                new BossSkillDefinition(
                    new BossRangedSkillDefinition(
                        rangedDuration,
                        rangedCooldown,
                        rangedAttackRange,
                        rangedDamage,
                        rangedAttackInterval,
                        rangedProjectileSpeed,
                        rangedProjectileLifetime),
                    new BossDashSkillDefinition(
                        dashSpeed,
                        dashDamage,
                        dashCooldown,
                        dashTriggerRange,
                        dashMaxDuration),
                    new BossExplodeSkillDefinition(
                        explodeChargeSeconds,
                        explodeRadius,
                        explodeDamage,
                        explodeCooldown,
                        explodeTriggerRange)));
        }
    }
}
