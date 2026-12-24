// @trace DR-40 DR-43 DR-51 SYS-02
namespace ZombieDoomsday.Gameplay.Player
{
    using UnityEngine;
    using ZombieDoomsday.Config;

    /// <summary>Placeholder tuning values; final numbers belong to the numeric design pass.</summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Player Config", fileName = "PlayerConfig")]
    public sealed class PlayerConfigAsset : RuntimeConfigAsset
    {
        public const float DefaultMaxHealth = 100f;
        public const float DefaultMoveSpeed = 4.5f;
        public const float DefaultRegenDelay = 3.5f;
        public const float DefaultRegenPerSecond = 10f;

        [SerializeField] private float maxHealth = DefaultMaxHealth;
        [SerializeField] private float moveSpeed = DefaultMoveSpeed;
        [SerializeField] private float regenDelaySeconds = DefaultRegenDelay;
        [SerializeField] private float regenPerSecond = DefaultRegenPerSecond;

        public PlayerDefinition ToDefinition()
        {
            return new PlayerDefinition(maxHealth, moveSpeed, regenDelaySeconds, regenPerSecond);
        }

        private void OnValidate()
        {
            maxHealth = Mathf.Max(1f, maxHealth);
            moveSpeed = Mathf.Max(0.1f, moveSpeed);
            regenDelaySeconds = Mathf.Max(0f, regenDelaySeconds);
            regenPerSecond = Mathf.Max(0f, regenPerSecond);
        }
    }
}
