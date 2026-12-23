// @trace DR-59 DR-62 SYS-01
namespace ZombieDoomsday.Gameplay.Rounds
{
    public readonly struct RoundDefinition
    {
        public readonly int ZombieCount;
        public readonly float SpawnInterval;
        public readonly int MaxAlive;
        public readonly float HealthMultiplier;
        public readonly float SpeedMultiplier;

        public RoundDefinition(int zombieCount, float spawnInterval, int maxAlive, float healthMultiplier, float speedMultiplier)
        {
            ZombieCount = zombieCount;
            SpawnInterval = spawnInterval;
            MaxAlive = maxAlive;
            HealthMultiplier = healthMultiplier;
            SpeedMultiplier = speedMultiplier;
        }
    }
}
