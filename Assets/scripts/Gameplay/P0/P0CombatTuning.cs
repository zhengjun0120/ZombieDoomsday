namespace ZombieDoomsday.Gameplay.P0
{
    using System;
    using UnityEngine;

    /// <summary>
    /// P0 placeholder numbers. These are deliberately simple and are expected to be
    /// replaced by the real config tables once the production gameplay systems exist.
    /// </summary>
    [Serializable]
    public sealed class P0CombatTuning
    {
        [Header("Player")]
        public float playerMoveSpeed = 6f;
        public float playerRadius = 0.35f;
        public float playerMaxHealth = 100f;

        [Header("Weapon")]
        public float fireInterval = 0.16f;
        public float bulletSpeed = 20f;
        public float bulletDamage = 34f;
        public float bulletLifetime = 2f;
        public float bulletSpawnOffset = 0.45f;
        public float bulletRadius = 0.15f;
        public int magazineSize = 12;
        public float reloadSeconds = 0.9f;

        [Header("Zombies")]
        public int zombieCount = 4;
        public float zombieMoveSpeed = 2.2f;
        public float zombieRadius = 0.35f;
        public float zombieMaxHealth = 100f;
        public float zombieAttackRange = 0.85f;
        public float zombieDamage = 10f;
        public float zombieAttackInterval = 1f;

        [Header("Animation")]
        public float walkAnimationFps = 10f;
        public float attackAnimationFps = 10f;
    }
}
