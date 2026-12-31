// @trace DR-52 DR-53 FR-04-03 SYS-04
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Zombies;

    /// <summary>
    /// Scene marker for a boss trigger area. The authored trigger collider (BoxCollider2D,
    /// Is Trigger) defines the walk-in area and the Spawn Point child defines where the boss
    /// appears. CombatDirector discovers every zone in the scene, reads the collider bounds
    /// once and polls the player position each frame (no physics callbacks), so a zone needs
    /// no Rigidbody2D / layer setup and stays fully editable in the Scene view.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossSpawnZoneView : MonoBehaviour
    {
        public const string DefaultBossTypeId = "zombie.boss";

        [Tooltip("Trigger collider that defines the walk-in area. Defaults to a Collider2D on this object.")]
        [SerializeField] private Collider2D zoneCollider;
        [Tooltip("Spawn Point child marker: the boss appears at this world position.")]
        [SerializeField] private Transform spawnPoint;
        [Tooltip("Optional marker collider: its bounds become the corridor-mouth air wall while this zone's boss fight is active.")]
        [SerializeField] private Collider2D barrierCollider;
        [Tooltip("Zombie kind spawned when the player enters the zone (Boss mechanic config id).")]
        [SerializeField] private string bossTypeId = DefaultBossTypeId;
        [SerializeField] private Color gizmoColor = new Color(1f, 0.25f, 0.35f, 0.85f);

        public string BossTypeId => string.IsNullOrEmpty(bossTypeId) ? DefaultBossTypeId : bossTypeId;

        /// <summary>World position where the zone's boss appears (falls back to the zone origin).</summary>
        public Vector2 SpawnPosition => spawnPoint != null ? (Vector2)spawnPoint.position : (Vector2)transform.position;

        /// <summary>World-space trigger rectangle from the trigger collider bounds; false when missing or empty.</summary>
        public bool TryGetArea(out Rect area)
        {
            Collider2D col = zoneCollider != null ? zoneCollider : GetComponent<Collider2D>();
            return TryGetBounds(col, out area);
        }

        /// <summary>
        /// World-space air wall rectangle read from the optional Barrier marker collider;
        /// false when the zone has no barrier marker (no wall is raised for that boss).
        /// </summary>
        public bool TryGetBarrierArea(out Rect area)
        {
            return TryGetBounds(barrierCollider, out area);
        }

        private static bool TryGetBounds(Collider2D col, out Rect area)
        {
            area = default(Rect);
            if (col == null)
            {
                return false;
            }

            Bounds bounds = col.bounds;
            if (bounds.size.x <= 0f || bounds.size.y <= 0f)
            {
                return false;
            }

            area = new Rect(bounds.min.x, bounds.min.y, bounds.size.x, bounds.size.y);
            return true;
        }

        /// <summary>Builds the per-run rule state for this zone (null when the trigger area is invalid).</summary>
        public BossSpawnZoneLogic CreateLogic()
        {
            Rect area;
            if (!TryGetArea(out area))
            {
                return null;
            }

            return new BossSpawnZoneLogic(area, SpawnPosition);
        }

        private void OnDrawGizmosSelected()
        {
            Rect area;
            if (TryGetArea(out area))
            {
                Gizmos.color = gizmoColor;
                Gizmos.DrawWireCube(
                    new Vector3(area.center.x, area.center.y, 0f),
                    new Vector3(area.width, area.height, 0f));
            }

            if (spawnPoint != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(spawnPoint.position, 0.6f);
                Gizmos.DrawLine(transform.position, spawnPoint.position);
            }

            Rect barrierArea;
            if (TryGetBarrierArea(out barrierArea))
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireCube(
                    new Vector3(barrierArea.center.x, barrierArea.center.y, 0f),
                    new Vector3(barrierArea.width, barrierArea.height, 0f));
            }
        }
    }
}
