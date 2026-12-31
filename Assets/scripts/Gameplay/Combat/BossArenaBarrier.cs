// @trace DR-52 DR-53 FR-04-03 SYS-04
namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;

    /// <summary>
    /// Runtime air wall sealing the corridor mouth while a boss fight is active. The director
    /// creates it when the boss spawns and removes it when that boss dies. It lives on its own
    /// layer (BossBarrier) that collides with the player layer and the default zombie/boss
    /// layer, so neither side can leave the arena; bullets skip the layer on their own.
    /// </summary>
    public static class BossArenaBarrier
    {
        // Project layers (ProjectSettings/TagManager.asset): 8 = BossBarrier.
        public const int BarrierLayer = 8;

        /// <summary>Creates a solid barrier box covering <paramref name="worldArea"/>; null when the area is empty.</summary>
        public static GameObject Create(Transform parent, Rect worldArea)
        {
            if (worldArea.width <= 0f || worldArea.height <= 0f)
            {
                return null;
            }

            var go = new GameObject("BossArenaBarrier");
            go.layer = BarrierLayer;
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            go.transform.position = new Vector3(worldArea.center.x, worldArea.center.y, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(worldArea.width, worldArea.height);
            Physics2D.SyncTransforms();
            return go;
        }
    }
}
