// @trace DR-38 DR-40 DR-41 DR-42 SYS-02
namespace ZombieDoomsday.Gameplay.Player
{
    public readonly struct PlayerDefinition
    {
        public readonly float MaxHealth;
        public readonly float MoveSpeed;
        public readonly float RegenDelay;
        public readonly float RegenPerSecond;

        public PlayerDefinition(float maxHealth, float moveSpeed, float regenDelay, float regenPerSecond)
        {
            MaxHealth = maxHealth;
            MoveSpeed = moveSpeed;
            RegenDelay = regenDelay;
            RegenPerSecond = regenPerSecond;
        }
    }
}
