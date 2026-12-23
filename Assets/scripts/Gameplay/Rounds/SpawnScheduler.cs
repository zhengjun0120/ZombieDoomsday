// @trace DR-59 FR-05-01 SYS-01
namespace ZombieDoomsday.Gameplay.Rounds
{
    /// <summary>
    /// Spawn pacing for one round: total count, interval and alive cap. Tick returns at
    /// most one spawn request per call; a blocked cap keeps the timer ready so the next
    /// free slot spawns immediately.
    /// </summary>
    public sealed class SpawnScheduler
    {
        private int total;
        private float interval;
        private int maxAlive;
        private int spawned;
        private float timer;

        public int RemainingToSpawn => total - spawned;
        public int SpawnedTotal => spawned;
        public bool AllSpawned => spawned >= total;
        public int MaxAlive => maxAlive;

        public void Begin(int totalZombies, float spawnInterval, int aliveCap)
        {
            total = totalZombies < 0 ? 0 : totalZombies;
            interval = spawnInterval < 0f ? 0f : spawnInterval;
            maxAlive = aliveCap < 1 ? 1 : aliveCap;
            spawned = 0;
            timer = 0f;
        }

        public int Tick(float deltaTime, int aliveCount)
        {
            if (AllSpawned)
            {
                return 0;
            }

            if (timer > 0f)
            {
                timer -= deltaTime;
                if (timer > 0f)
                {
                    return 0;
                }
            }

            if (aliveCount >= maxAlive)
            {
                return 0;
            }

            spawned++;
            timer = interval;
            return 1;
        }
    }
}
