// @trace DR-53 DR-54 DR-57 FR-04-03 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    /// <summary>Active skill of the boss zombie; None = default melee chase.</summary>
    public enum BossSkillState
    {
        None = 0,
        Ranged = 1,
        Dash = 2,
        Explode = 3
    }

    /// <summary>Boss skill 1 numbers: switch to ranged attack mode for a while and shoot projectiles.</summary>
    public readonly struct BossRangedSkillDefinition
    {
        public readonly float Duration;
        public readonly float Cooldown;
        public readonly float AttackRange;
        public readonly float Damage;
        public readonly float AttackInterval;
        public readonly float ProjectileSpeed;
        public readonly float ProjectileLifetime;

        public BossRangedSkillDefinition(
            float duration,
            float cooldown,
            float attackRange,
            float damage,
            float attackInterval,
            float projectileSpeed,
            float projectileLifetime)
        {
            Duration = duration < 0f ? 0f : duration;
            Cooldown = cooldown < 0f ? 0f : cooldown;
            AttackRange = attackRange < 0f ? 0f : attackRange;
            Damage = damage < 0f ? 0f : damage;
            AttackInterval = attackInterval <= 0f ? 0.01f : attackInterval;
            ProjectileSpeed = projectileSpeed;
            ProjectileLifetime = projectileLifetime;
        }

        public bool Enabled => Duration > 0f && Damage > 0f && AttackRange > 0f;
    }

    /// <summary>Boss skill 2 numbers: dash toward the player until hitting a wall, damaging on contact.</summary>
    public readonly struct BossDashSkillDefinition
    {
        public readonly float Speed;
        public readonly float Damage;
        public readonly float Cooldown;
        public readonly float TriggerRange;
        public readonly float MaxDuration;

        public BossDashSkillDefinition(float speed, float damage, float cooldown, float triggerRange, float maxDuration)
        {
            Speed = speed < 0f ? 0f : speed;
            Damage = damage < 0f ? 0f : damage;
            Cooldown = cooldown < 0f ? 0f : cooldown;
            TriggerRange = triggerRange < 0f ? 0f : triggerRange;
            MaxDuration = maxDuration <= 0f ? 0.01f : maxDuration;
        }

        public bool Enabled => Speed > 0f && Damage > 0f && TriggerRange > 0f;
    }

    /// <summary>Boss skill 3 numbers: stand still for ChargeSeconds, then explode in a radius.</summary>
    public readonly struct BossExplodeSkillDefinition
    {
        public readonly float ChargeSeconds;
        public readonly float Radius;
        public readonly float Damage;
        public readonly float Cooldown;
        public readonly float TriggerRange;

        public BossExplodeSkillDefinition(float chargeSeconds, float radius, float damage, float cooldown, float triggerRange)
        {
            ChargeSeconds = chargeSeconds < 0f ? 0f : chargeSeconds;
            Radius = radius < 0f ? 0f : radius;
            Damage = damage < 0f ? 0f : damage;
            Cooldown = cooldown < 0f ? 0f : cooldown;
            TriggerRange = triggerRange < 0f ? 0f : triggerRange;
        }

        public bool Enabled => Radius > 0f && Damage > 0f && TriggerRange > 0f;
    }

    /// <summary>All three boss skill groups (ranged mode, dash, explode) carried on the zombie definition.</summary>
    public readonly struct BossSkillDefinition
    {
        public readonly BossRangedSkillDefinition Ranged;
        public readonly BossDashSkillDefinition Dash;
        public readonly BossExplodeSkillDefinition Explode;

        public BossSkillDefinition(BossRangedSkillDefinition ranged, BossDashSkillDefinition dash, BossExplodeSkillDefinition explode)
        {
            Ranged = ranged;
            Dash = dash;
            Explode = explode;
        }
    }

    /// <summary>
    /// Pure C# skill state machine for the boss zombie. While no skill is active the boss
    /// behaves like a normal melee zombie. Skill priority when several are ready and in
    /// range: Explode (close) -> Dash (mid) -> Ranged (line of sight). Each skill's cooldown
    /// starts when that skill finishes; once spent it stays on cooldown while other skills
    /// may still trigger. The view drives movement / projectiles / explosion from the state
    /// this class returns.
    /// </summary>
    public sealed class BossZombieSkills
    {
        private readonly BossSkillDefinition definition;
        private BossSkillState state = BossSkillState.None;
        private float stateRemaining;
        private float rangedCooldown;
        private float dashCooldown;
        private float explodeCooldown;
        private float rangedAttackTimer;
        private bool dashHitPlayer;
        private bool explosionDue;

        public BossZombieSkills(BossSkillDefinition definition)
        {
            this.definition = definition;
        }

        public BossSkillDefinition Definition => definition;
        public BossSkillState State => state;
        public float StateRemaining => stateRemaining;
        internal float RangedAttackRemaining => rangedAttackTimer;
        public float RangedCooldown => rangedCooldown;
        public float DashCooldown => dashCooldown;
        public float ExplodeCooldown => explodeCooldown;
        public bool DashHitPlayer => dashHitPlayer;

        /// <summary>True during Ranged mode when the next shot interval has elapsed.</summary>
        public bool RangedAttackReady => state == BossSkillState.Ranged && rangedAttackTimer <= 0f;

        /// <summary>
        /// Advances timers and picks the next skill when idle. Returns the active state for
        /// this frame. When an Explode charge completes the state returns to None and
        /// <see cref="ConsumeExplosionTrigger"/> reports that the blast is due once.
        /// </summary>
        public BossSkillState Tick(float deltaTime, float distanceToPlayer, bool hasLineOfSight)
        {
            if (deltaTime > 0f)
            {
                rangedCooldown = Decrease(rangedCooldown, deltaTime);
                dashCooldown = Decrease(dashCooldown, deltaTime);
                explodeCooldown = Decrease(explodeCooldown, deltaTime);
            }

            if (state != BossSkillState.None)
            {
                if (deltaTime > 0f)
                {
                    stateRemaining -= deltaTime;
                    if (state == BossSkillState.Ranged)
                    {
                        rangedAttackTimer = Decrease(rangedAttackTimer, deltaTime);
                    }
                }

                if (stateRemaining <= 0f)
                {
                    FinishCurrentSkill();
                }

                return state;
            }

            BossSkillDefinition skills = definition;
            if (explodeCooldown <= 0f && skills.Explode.Enabled && distanceToPlayer <= skills.Explode.TriggerRange)
            {
                state = BossSkillState.Explode;
                stateRemaining = skills.Explode.ChargeSeconds;
                return state;
            }

            if (dashCooldown <= 0f && skills.Dash.Enabled && distanceToPlayer <= skills.Dash.TriggerRange)
            {
                state = BossSkillState.Dash;
                stateRemaining = skills.Dash.MaxDuration;
                dashHitPlayer = false;
                return state;
            }

            if (rangedCooldown <= 0f && skills.Ranged.Enabled && hasLineOfSight && distanceToPlayer <= skills.Ranged.AttackRange)
            {
                state = BossSkillState.Ranged;
                stateRemaining = skills.Ranged.Duration;
                rangedAttackTimer = 0f;
                return state;
            }

            return state;
        }

        /// <summary>Marks the player as hit by the current dash; true only for the first hit of that dash.</summary>
        public bool TryMarkDashHitPlayer()
        {
            if (state != BossSkillState.Dash || dashHitPlayer)
            {
                return false;
            }

            dashHitPlayer = true;
            return true;
        }

        /// <summary>Ends the current dash early (ran into a wall / obstacle) and starts its cooldown.</summary>
        public void EndDash()
        {
            if (state == BossSkillState.Dash)
            {
                FinishCurrentSkill();
            }
        }

        /// <summary>Records one ranged shot so the next one waits for the ranged attack interval.</summary>
        public void NotifyRangedShot()
        {
            if (state == BossSkillState.Ranged)
            {
                rangedAttackTimer = definition.Ranged.AttackInterval;
            }
        }

        /// <summary>True exactly once after an Explode charge completes; clears the pending blast.</summary>
        public bool ConsumeExplosionTrigger()
        {
            if (!explosionDue)
            {
                return false;
            }

            explosionDue = false;
            return true;
        }

        private void FinishCurrentSkill()
        {
            BossSkillState finished = state;
            state = BossSkillState.None;
            stateRemaining = 0f;
            switch (finished)
            {
                case BossSkillState.Ranged:
                    rangedCooldown = definition.Ranged.Cooldown;
                    break;
                case BossSkillState.Dash:
                    dashCooldown = definition.Dash.Cooldown;
                    dashHitPlayer = false;
                    break;
                case BossSkillState.Explode:
                    explodeCooldown = definition.Explode.Cooldown;
                    explosionDue = true;
                    break;
            }
        }

        private static float Decrease(float value, float deltaTime)
        {
            // Tiny leftovers from float subtraction (e.g. 10 - 9.9 - 0.1) must count as elapsed
            // so a cooldown finishes exactly on time instead of staying a few microseconds above 0.
            float next = value - deltaTime;
            return next > 0.0001f ? next : 0f;
        }
    }
}
