// @trace DR-98 DR-105 SYS-05 SYS-07
namespace ZombieDoomsday.Gameplay.Combat
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.Tilemaps;

    /// <summary>
    /// Environment objects (scene objects named "Environment") act like walls: every
    /// descendant gets a collider matching its sprite silhouette (Tilemaps get a
    /// TilemapCollider2D, whose tile colliderType decides which tiles block), so the
    /// objects stop the player and zombies physically without blocking transparent
    /// sprite margins. MapSceneTiles additionally treats the covered floor cells as wall
    /// cells for navigation. The same helper is called at runtime (MapSceneTiles.Capture)
    /// and by the editor menu (ZombieDoomsday/Environment/Add Sprite Colliders) so saved
    /// scenes and unsaved ones behave identically.
    /// </summary>
    public static class EnvironmentObstacles
    {
        public const string ObjectName = "Environment";

        /// <summary>Overlap (world units, per axis) a collider must have with a cell to block it.</summary>
        public const float MinCellOverlap = 0.05f;

        private const float CellEpsilon = 0.0001f;

        public static bool IsEnvironmentObject(string objectName)
        {
            return string.Equals(objectName, ObjectName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Collects every object named Environment under the given root (any depth).</summary>
        public static void CollectEnvironmentRoots(GameObject sceneRoot, List<GameObject> results)
        {
            if (sceneRoot == null || results == null)
            {
                return;
            }

            Transform rootTransform = sceneRoot.transform;
            CollectEnvironmentTransforms(rootTransform, results);
        }

        private static void CollectEnvironmentTransforms(Transform node, List<GameObject> results)
        {
            if (node == null)
            {
                return;
            }

            if (IsEnvironmentObject(node.name) && !results.Contains(node.gameObject))
            {
                results.Add(node.gameObject);
            }

            for (int i = 0; i < node.childCount; i++)
            {
                CollectEnvironmentTransforms(node.GetChild(i), results);
            }
        }

        /// <summary>
        /// Adds missing colliders below the Environment object: SpriteRenderer objects get a
        /// PolygonCollider2D built from the sprite's generated physics shape (tight alpha
        /// outline, so transparent sprite margins do not block; falling back to a
        /// BoxCollider2D from the sprite bounds when the sprite has no physics shape),
        /// respecting flipX/flipY. Tilemaps get a TilemapCollider2D. Existing blocking
        /// colliders are left untouched. Returns the number of added colliders.
        /// </summary>
        public static int EnsureColliders(GameObject environmentRoot)
        {
            if (environmentRoot == null)
            {
                return 0;
            }

            int added = 0;
            SpriteRenderer[] renderers = environmentRoot.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer renderer = renderers[i];
                if (renderer == null || renderer.sprite == null || !renderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (HasBlockingCollider(renderer.gameObject))
                {
                    continue;
                }

                if (!TryAddSpritePolygonCollider(renderer))
                {
                    AddSpriteBoundsBoxCollider(renderer);
                }

                added++;
            }

            Tilemap[] maps = environmentRoot.GetComponentsInChildren<Tilemap>(true);
            for (int i = 0; i < maps.Length; i++)
            {
                Tilemap map = maps[i];
                if (map == null || !map.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (map.GetComponent<TilemapCollider2D>() != null || map.GetComponent<CompositeCollider2D>() != null)
                {
                    continue;
                }

                map.gameObject.AddComponent<TilemapCollider2D>();
                added++;
            }

            return added;
        }

        /// <summary>
        /// Builds a PolygonCollider2D from the sprite's physics shape (generated from the
        /// opaque alpha outline when "Generate Physics Shape" is enabled on the texture).
        /// Returns false when the sprite has no usable physics shape.
        /// </summary>
        private static bool TryAddSpritePolygonCollider(SpriteRenderer renderer)
        {
            Sprite sprite = renderer.sprite;
            int shapeCount = sprite.GetPhysicsShapeCount();
            if (shapeCount <= 0)
            {
                return false;
            }

            var paths = new List<Vector2[]>();
            var points = new List<Vector2>();
            for (int i = 0; i < shapeCount; i++)
            {
                points.Clear();
                sprite.GetPhysicsShape(i, points);
                if (points.Count < 3)
                {
                    continue;
                }

                Vector2[] path = points.ToArray();
                if (renderer.flipX || renderer.flipY)
                {
                    for (int p = 0; p < path.Length; p++)
                    {
                        if (renderer.flipX)
                        {
                            path[p].x = -path[p].x;
                        }

                        if (renderer.flipY)
                        {
                            path[p].y = -path[p].y;
                        }
                    }
                }

                paths.Add(path);
            }

            if (paths.Count == 0)
            {
                return false;
            }

            PolygonCollider2D polygon = renderer.gameObject.AddComponent<PolygonCollider2D>();
            polygon.pathCount = paths.Count;
            for (int i = 0; i < paths.Count; i++)
            {
                polygon.SetPath(i, paths[i]);
            }

            return true;
        }

        /// <summary>Fallback for sprites without a physics shape: a box over the full sprite bounds.</summary>
        private static void AddSpriteBoundsBoxCollider(SpriteRenderer renderer)
        {
            Bounds spriteBounds = renderer.sprite.bounds;
            Vector2 center = spriteBounds.center;
            if (renderer.flipX)
            {
                center.x = -center.x;
            }

            if (renderer.flipY)
            {
                center.y = -center.y;
            }

            BoxCollider2D box = renderer.gameObject.AddComponent<BoxCollider2D>();
            box.offset = center;
            box.size = spriteBounds.size;
        }

        /// <summary>True when the object already has an enabled, non-trigger Collider2D.</summary>
        public static bool HasBlockingCollider(GameObject target)
        {
            if (target == null)
            {
                return false;
            }

            Collider2D[] colliders = target.GetComponents<Collider2D>();
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider2D collider = colliders[i];
                if (collider != null && collider.enabled && !collider.isTrigger)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Collects the world-space bounds of active, blocking, non-tilemap colliders below
        /// the Environment object. Tilemap layers are handled through tile colliderType in
        /// MapSceneTiles.HasWall instead of their whole-map bounds.
        /// </summary>
        public static void CollectBlockerBounds(GameObject environmentRoot, List<Bounds> results)
        {
            if (environmentRoot == null || results == null)
            {
                return;
            }

            Collider2D[] colliders = environmentRoot.GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider2D collider = colliders[i];
                if (collider == null || collider is TilemapCollider2D
                    || collider.gameObject.GetComponent<Tilemap>() != null)
                {
                    continue;
                }

                if (!collider.enabled || collider.isTrigger || !collider.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Bounds bounds;
                if (TryGetWorldBounds(collider, out bounds))
                {
                    results.Add(bounds);
                }
            }
        }

        /// <summary>
        /// World-space AABB of a blocking collider. BoxCollider2D is computed from the
        /// transform matrix so it works even before the physics transform sync (editor
        /// tests); all other collider types use Collider2D.bounds.
        /// </summary>
        public static bool TryGetWorldBounds(Collider2D collider, out Bounds bounds)
        {
            bounds = default(Bounds);
            if (collider == null)
            {
                return false;
            }

            var box = collider as BoxCollider2D;
            if (box != null)
            {
                Vector2 size = box.size;
                if (size.x <= 0f || size.y <= 0f)
                {
                    return false;
                }

                Vector2 min = box.offset - size * 0.5f;
                Vector2 max = box.offset + size * 0.5f;
                Transform t = box.transform;
                Vector3 p0 = t.TransformPoint(new Vector3(min.x, min.y, 0f));
                Vector3 p1 = t.TransformPoint(new Vector3(min.x, max.y, 0f));
                Vector3 p2 = t.TransformPoint(new Vector3(max.x, min.y, 0f));
                Vector3 p3 = t.TransformPoint(new Vector3(max.x, max.y, 0f));
                float minX = Mathf.Min(Mathf.Min(p0.x, p1.x), Mathf.Min(p2.x, p3.x));
                float maxX = Mathf.Max(Mathf.Max(p0.x, p1.x), Mathf.Max(p2.x, p3.x));
                float minY = Mathf.Min(Mathf.Min(p0.y, p1.y), Mathf.Min(p2.y, p3.y));
                float maxY = Mathf.Max(Mathf.Max(p0.y, p1.y), Mathf.Max(p2.y, p3.y));
                bounds = new Bounds(
                    new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0f),
                    new Vector3(maxX - minX, maxY - minY, 0f));
                return bounds.size.x > 0f && bounds.size.y > 0f;
            }

            var polygon = collider as PolygonCollider2D;
            if (polygon != null)
            {
                bool any = false;
                float minX = float.MaxValue;
                float maxX = float.MinValue;
                float minY = float.MaxValue;
                float maxY = float.MinValue;
                Transform polygonTransform = polygon.transform;
                int pathCount = polygon.pathCount;
                for (int p = 0; p < pathCount; p++)
                {
                    Vector2[] path = polygon.GetPath(p);
                    if (path == null)
                    {
                        continue;
                    }

                    for (int i = 0; i < path.Length; i++)
                    {
                        Vector3 world = polygonTransform.TransformPoint(new Vector3(path[i].x, path[i].y, 0f));
                        if (world.x < minX) minX = world.x;
                        if (world.x > maxX) maxX = world.x;
                        if (world.y < minY) minY = world.y;
                        if (world.y > maxY) maxY = world.y;
                        any = true;
                    }
                }

                if (!any || maxX <= minX || maxY <= minY)
                {
                    return false;
                }

                bounds = new Bounds(
                    new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, 0f),
                    new Vector3(maxX - minX, maxY - minY, 0f));
                return true;
            }

            bounds = collider.bounds;
            return bounds.size.x > 0f && bounds.size.y > 0f;
        }

        /// <summary>
        /// Appends every world cell (cell c covers [c, c+1) on both axes) whose overlap with
        /// the bounds exceeds minOverlap on both axes. Thin edge contacts do not block.
        /// </summary>
        public static void AppendCoveredCells(Bounds bounds, List<Vector2Int> results, float minOverlap = MinCellOverlap)
        {
            if (results == null || bounds.size.x <= 0f || bounds.size.y <= 0f)
            {
                return;
            }

            float minXWorld = Mathf.Min(bounds.min.x, bounds.max.x);
            float maxXWorld = Mathf.Max(bounds.min.x, bounds.max.x);
            float minYWorld = Mathf.Min(bounds.min.y, bounds.max.y);
            float maxYWorld = Mathf.Max(bounds.min.y, bounds.max.y);

            int minX = Mathf.FloorToInt(minXWorld);
            int maxX = Mathf.FloorToInt(maxXWorld - CellEpsilon);
            int minY = Mathf.FloorToInt(minYWorld);
            int maxY = Mathf.FloorToInt(maxYWorld - CellEpsilon);
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float overlapX = Mathf.Min(maxXWorld, x + 1f) - Mathf.Max(minXWorld, x);
                    float overlapY = Mathf.Min(maxYWorld, y + 1f) - Mathf.Max(minYWorld, y);
                    if (overlapX > minOverlap && overlapY > minOverlap)
                    {
                        results.Add(new Vector2Int(x, y));
                    }
                }
            }
        }
    }
}
