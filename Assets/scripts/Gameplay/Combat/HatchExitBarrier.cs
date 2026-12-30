// @trace DR-108 DR-110 SYS-05
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;

    /// <summary>
    /// Invisible player-only barrier on every spawn hatch exit cell. Hatches must stay
    /// passable for zombies (they walk in through the exit once the boards are torn), so
    /// the barrier lives on its own layer that collides with the player layer only;
    /// zombies, bullets, drops and walls on the default layer ignore it. Without it the
    /// player can walk through an open hatch into the empty space outside the map.
    /// </summary>
    public static class HatchExitBarrier
    {
        // Project layers (ProjectSettings/TagManager.asset): 6 = Player, 7 = HatchBarrier.
        public const int PlayerLayer = 6;
        public const int BarrierLayer = 7;
        private const int DefaultLayer = 0;

        public static void Install(Transform runtimeRoot, PlayerView player, Vector2Int[] exitWorldCells)
        {
            if (runtimeRoot == null || exitWorldCells == null)
            {
                return;
            }

            if (player != null)
            {
                player.gameObject.layer = PlayerLayer;
            }

            // Layer 7 ignores layer 0 (zombies, bullets, drops, walls); it still collides
            // with the player layer 6, so only the player is stopped at the hatch exit.
            Physics2D.IgnoreLayerCollision(BarrierLayer, DefaultLayer, true);

            for (int i = 0; i < exitWorldCells.Length; i++)
            {
                Vector2Int cell = exitWorldCells[i];
                var go = new GameObject("HatchExitBarrier_" + cell.x + "_" + cell.y);
                go.layer = BarrierLayer;
                go.transform.SetParent(runtimeRoot, false);
                go.transform.position = new Vector3(cell.x + 0.5f, cell.y + 0.5f, 0f);
                var box = go.AddComponent<BoxCollider2D>();
                box.size = Vector2.one;
            }
        }
    }
}
