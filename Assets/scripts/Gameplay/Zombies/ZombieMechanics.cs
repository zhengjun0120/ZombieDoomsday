// @trace DR-53 DR-54 DR-57 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    using System.Collections.Generic;

    /// <summary>
    /// Zombie mechanic category. Each kind maps to an <see cref="IZombieMechanic"/> strategy
    /// (how the zombie decides to stop and attack); the numeric values of a kind live on its
    /// matching <see cref="ZombieConfigAsset"/> subclass and are tuned in the Inspector.
    /// Adding a new kind = new config subclass + new mechanic class registered in
    /// <see cref="ZombieMechanicRegistry"/>; no director or view branching is needed.
    /// </summary>
    public enum ZombieMechanicKind
    {
        Melee = 0,
        Ranged = 1,
        Exploder = 2,
        Boss = 3
    }

    /// <summary>View-side bridge a mechanic uses to act on the world (implemented by ZombieView).</summary>
    public interface IZombieAttackHost
    {
        float DistanceToTarget { get; }
        bool HasLineOfSight { get; }
        void DealMeleeDamage(float damage);
        void FireProjectileAtTarget(float speed, float damage, float lifetime);
    }

    /// <summary>Strategy that turns a zombie kind's numeric stats into stop/attack decisions.</summary>
    public interface IZombieMechanic
    {
        ZombieMechanicKind Kind { get; }

        /// <summary>Distance at which the zombie stops approaching and attacks.</summary>
        float StopDistance(ZombieDefinition definition);

        /// <summary>Maximum distance at which an attack can land.</summary>
        float MaxAttackDistance(ZombieDefinition definition);

        /// <summary>True when the zombie should stop and attack now (range, and line of sight for ranged).</summary>
        bool CanEngage(ZombieDefinition definition, IZombieAttackHost host);

        /// <summary>Attempts one attack (respecting the runtime cooldown). Pure C#.</summary>
        bool TryAttack(ZombieDefinition definition, ZombieRuntime runtime, IZombieAttackHost host);
    }

    /// <summary>Melee: closes to the attack range, damages the player on the attack cooldown.</summary>
    public sealed class MeleeZombieMechanic : IZombieMechanic
    {
        public ZombieMechanicKind Kind => ZombieMechanicKind.Melee;

        public float StopDistance(ZombieDefinition definition)
        {
            return definition.AttackRange;
        }

        public float MaxAttackDistance(ZombieDefinition definition)
        {
            return definition.AttackRange;
        }

        public bool CanEngage(ZombieDefinition definition, IZombieAttackHost host)
        {
            return host != null && host.DistanceToTarget <= MaxAttackDistance(definition);
        }

        public bool TryAttack(ZombieDefinition definition, ZombieRuntime runtime, IZombieAttackHost host)
        {
            if (host == null || host.DistanceToTarget > MaxAttackDistance(definition))
            {
                return false;
            }

            if (!runtime.TryAttack())
            {
                return false;
            }

            host.DealMeleeDamage(runtime.AttackDamage);
            return true;
        }
    }

    /// <summary>
    /// Ranged: approaches until the preferred range, then stops and fires a projectile at the
    /// target on the attack cooldown while inside the shoot range with a clear line of sight.
    /// </summary>
    public sealed class RangedZombieMechanic : IZombieMechanic
    {
        public ZombieMechanicKind Kind => ZombieMechanicKind.Ranged;

        public float StopDistance(ZombieDefinition definition)
        {
            return definition.PreferredRange > 0f ? definition.PreferredRange : definition.AttackRange;
        }

        public float MaxAttackDistance(ZombieDefinition definition)
        {
            return definition.AttackRange;
        }

        public bool CanEngage(ZombieDefinition definition, IZombieAttackHost host)
        {
            return host != null && host.DistanceToTarget <= MaxAttackDistance(definition) && host.HasLineOfSight;
        }

        public bool TryAttack(ZombieDefinition definition, ZombieRuntime runtime, IZombieAttackHost host)
        {
            if (host == null || host.DistanceToTarget > MaxAttackDistance(definition) || !host.HasLineOfSight)
            {
                return false;
            }

            if (!runtime.TryAttack())
            {
                return false;
            }

            host.FireProjectileAtTarget(definition.ProjectileSpeed, runtime.AttackDamage, definition.ProjectileLifetime);
            return true;
        }
    }

    /// <summary>
    /// Exploder: walks up and melee-attacks like a normal zombie while alive; its real threat
    /// is the death explosion, triggered by CombatDirector when the killing hit lands
    /// (ExplosionRadius / ExplosionDamage on the definition).
    /// </summary>
    public sealed class ExploderZombieMechanic : IZombieMechanic
    {
        public ZombieMechanicKind Kind => ZombieMechanicKind.Exploder;

        public float StopDistance(ZombieDefinition definition)
        {
            return definition.AttackRange;
        }

        public float MaxAttackDistance(ZombieDefinition definition)
        {
            return definition.AttackRange;
        }

        public bool CanEngage(ZombieDefinition definition, IZombieAttackHost host)
        {
            return host != null && host.DistanceToTarget <= MaxAttackDistance(definition);
        }

        public bool TryAttack(ZombieDefinition definition, ZombieRuntime runtime, IZombieAttackHost host)
        {
            if (host == null || host.DistanceToTarget > MaxAttackDistance(definition))
            {
                return false;
            }

            if (!runtime.TryAttack())
            {
                return false;
            }

            host.DealMeleeDamage(runtime.AttackDamage);
            return true;
        }
    }

    /// <summary>
    /// Boss default state: behaves like a melee zombie (approach and swing). Its three
    /// special skills (ranged mode, dash, explode) are driven by <see cref="BossZombieSkills"/>
    /// in the view while this mechanic handles the normal melee chase between skills.
    /// </summary>
    public sealed class BossZombieMechanic : IZombieMechanic
    {
        public ZombieMechanicKind Kind => ZombieMechanicKind.Boss;

        public float StopDistance(ZombieDefinition definition)
        {
            return definition.AttackRange;
        }

        public float MaxAttackDistance(ZombieDefinition definition)
        {
            return definition.AttackRange;
        }

        public bool CanEngage(ZombieDefinition definition, IZombieAttackHost host)
        {
            return host != null && host.DistanceToTarget <= MaxAttackDistance(definition);
        }

        public bool TryAttack(ZombieDefinition definition, ZombieRuntime runtime, IZombieAttackHost host)
        {
            if (host == null || host.DistanceToTarget > MaxAttackDistance(definition))
            {
                return false;
            }

            if (!runtime.TryAttack())
            {
                return false;
            }

            host.DealMeleeDamage(runtime.AttackDamage);
            return true;
        }
    }

    /// <summary>
    /// Built-in mechanic registry. Register additional mechanics here (or from a bootstrap
    /// initializer); unknown kinds fall back to melee so a misconfigured asset never freezes.
    /// </summary>
    public static class ZombieMechanicRegistry
    {
        private static readonly Dictionary<ZombieMechanicKind, IZombieMechanic> Mechanics =
            new Dictionary<ZombieMechanicKind, IZombieMechanic>();

        static ZombieMechanicRegistry()
        {
            Register(new MeleeZombieMechanic());
            Register(new RangedZombieMechanic());
            Register(new ExploderZombieMechanic());
            Register(new BossZombieMechanic());
        }

        public static void Register(IZombieMechanic mechanic)
        {
            if (mechanic != null)
            {
                Mechanics[mechanic.Kind] = mechanic;
            }
        }

        public static IZombieMechanic Resolve(ZombieMechanicKind kind)
        {
            IZombieMechanic mechanic;
            if (Mechanics.TryGetValue(kind, out mechanic))
            {
                return mechanic;
            }

            return Mechanics[ZombieMechanicKind.Melee];
        }
    }
}
