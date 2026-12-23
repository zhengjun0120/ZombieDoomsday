// @trace DR-40 DR-43 DR-51 SYS-02
namespace ZombieDoomsday.Gameplay.Player
{
    using UnityEngine;
    using ZombieDoomsday.Config;

    /// <summary>Placeholder tuning values; final numbers belong to the numeric design pass.</summary>
    [CreateAssetMenu(menuName = "ZombieDoomsday/Player Config", fileName = "PlayerConfig")]
    public sealed class PlayerConfigAsset : RuntimeConfigAsset
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float moveSpeed = 4.5f;
        [SerializeField] private float regenDelaySeconds = 3.5f;
        [SerializeField] private float regenPerSecond = 10f;

        public PlayerDefinition ToDefinition()
        {
            return new PlayerDefinition(maxHealth, moveSpeed, regenDelaySeconds, regenPerSecond);
        }
    }
}
