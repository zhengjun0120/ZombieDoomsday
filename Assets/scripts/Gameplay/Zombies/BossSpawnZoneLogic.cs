// @trace DR-52 DR-53 FR-04-03 SYS-04
namespace ZombieDoomsday.Gameplay.Zombies
{
    using UnityEngine;

    /// <summary>
    /// Pure rule for a scene-authored boss trigger area: once per run, the first time the
    /// player stands inside the rectangle the zone fires and exposes the boss spawn point.
    /// The director owns the actual spawning; this class only answers "has the player
    /// stepped into the area yet" so it stays EditMode-testable without physics.
    /// </summary>
    public sealed class BossSpawnZoneLogic
    {
        private readonly Rect area;
        private readonly Vector2 spawnPoint;

        public BossSpawnZoneLogic(Rect area, Vector2 spawnPoint)
        {
            this.area = area;
            this.spawnPoint = spawnPoint;
        }

        /// <summary>World-space trigger rectangle (min corner + size).</summary>
        public Rect Area => area;

        /// <summary>World position where the zone's boss appears.</summary>
        public Vector2 SpawnPoint => spawnPoint;

        /// <summary>True after the zone fired; stays true until <see cref="Reset"/>.</summary>
        public bool Triggered { get; private set; }

        public bool Contains(Vector2 point)
        {
            return area.width > 0f && area.height > 0f && area.Contains(point);
        }

        /// <summary>
        /// Fires once: returns true on the call where the player first stands inside the
        /// area; false while outside or after it already fired.
        /// </summary>
        public bool TryTrigger(Vector2 playerPosition)
        {
            if (Triggered || !Contains(playerPosition))
            {
                return false;
            }

            Triggered = true;
            return true;
        }

        /// <summary>Re-arms the zone for a fresh run.</summary>
        public void Reset()
        {
            Triggered = false;
        }
    }
}
