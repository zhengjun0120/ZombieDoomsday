// @trace DR-115 DR-116 SYS-04 SYS-05 SYS-07
namespace ZombieDoomsday.EditModeTests
{
    using System.Collections.Generic;
    using NUnit.Framework;
    using UnityEditor;
    using UnityEngine;
    using UnityEngine.Tilemaps;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Navigation;

    public sealed class EnvironmentObstacleTests
    {
        private const string CounterSpritePath = "Assets/Art/wastland/props/prop_wastland_counter.png";
        private readonly List<Object> cleanup = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = cleanup.Count - 1; i >= 0; i--)
            {
                if (cleanup[i] != null)
                {
                    Object.DestroyImmediate(cleanup[i]);
                    cleanup[i] = null;
                }
            }

            cleanup.Clear();
        }

        private T Track<T>(T obj) where T : Object
        {
            cleanup.Add(obj);
            return obj;
        }

        private Sprite MakeSprite(int width, int height, float pixelsPerUnit, Vector2 pivot)
        {
            var texture = Track(new Texture2D(width, height));
            return Track(Sprite.Create(texture, new Rect(0f, 0f, width, height), pivot, pixelsPerUnit));
        }

        private Tilemap MakeLayer(GameObject gridGo, string name, bool withCollider)
        {
            var layerGo = new GameObject(name);
            layerGo.transform.SetParent(gridGo.transform, false);
            var map = layerGo.AddComponent<Tilemap>();
            if (withCollider)
            {
                layerGo.AddComponent<TilemapCollider2D>();
            }

            return map;
        }

        [Test]
        public void AppendCoveredCells_BlocksCoveredCells_AndIgnoresThinEdgeContact()
        {
            var cells = new List<Vector2Int>();
            EnvironmentObstacles.AppendCoveredCells(
                new Bounds(new Vector3(0.5f, 0.5f, 0f), new Vector3(1f, 1f, 0f)), cells);
            CollectionAssert.AreEquivalent(new[] { new Vector2Int(0, 0) }, cells);

            cells.Clear();
            EnvironmentObstacles.AppendCoveredCells(
                new Bounds(new Vector3(1.5f, 0.5f, 0f), new Vector3(2f, 1f, 0f)), cells);
            CollectionAssert.AreEquivalent(
                new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) }, cells);

            cells.Clear();
            // Covers cell (1,0) [1,2] and extends 0.02 into cells (0,0) and (2,0): below MinCellOverlap.
            EnvironmentObstacles.AppendCoveredCells(
                new Bounds(new Vector3(1.5f, 0.5f, 0f), new Vector3(1.04f, 1f, 0f)), cells);
            CollectionAssert.AreEquivalent(new[] { new Vector2Int(1, 0) }, cells);
        }

        [Test]
        public void EnsureColliders_SpriteWithoutPhysicsShape_FallsBackToBox_AndFlip_AndIsIdempotent()
        {
            Sprite sprite = MakeSprite(8, 4, 4f, new Vector2(0f, 0f)); // 2 x 1 units, pivot bottom-left
            Assert.AreEqual(0, sprite.GetPhysicsShapeCount(), "runtime-created sprite has no physics shape");
            var env = Track(new GameObject(EnvironmentObstacles.ObjectName));
            var crate = new GameObject("Crate");
            crate.transform.SetParent(env.transform, false);
            var renderer = crate.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.flipX = true;

            int added = EnvironmentObstacles.EnsureColliders(env);
            Assert.AreEqual(1, added);

            BoxCollider2D box = crate.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(box, "a sprite without a physics shape falls back to a bounds-sized BoxCollider2D");
            Assert.AreEqual(new Vector2(2f, 1f), box.size, "collider size matches the sprite bounds");
            Assert.AreEqual(new Vector2(-1f, 0.5f), box.offset, "flipX mirrors the sprite center around the pivot");

            Assert.AreEqual(0, EnvironmentObstacles.EnsureColliders(env), "existing blocking collider is kept");
            Assert.AreSame(box, crate.GetComponent<BoxCollider2D>());
        }

        [Test]
        public void EnsureColliders_ImportedSpriteBuildsTightPolygonFromPhysicsShape()
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CounterSpritePath);
            Assert.IsNotNull(sprite, "prop sprite asset must exist at " + CounterSpritePath);
            Assert.Greater(sprite.GetPhysicsShapeCount(), 0, "prop sprite must be imported with Generate Physics Shape");

            var env = Track(new GameObject(EnvironmentObstacles.ObjectName));
            var counter = new GameObject("Counter");
            counter.transform.SetParent(env.transform, false);
            var renderer = counter.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;

            Assert.AreEqual(1, EnvironmentObstacles.EnsureColliders(env));
            PolygonCollider2D polygon = counter.GetComponent<PolygonCollider2D>();
            Assert.IsNotNull(polygon, "sprites with a physics shape get a tight PolygonCollider2D");
            Assert.IsNull(counter.GetComponent<BoxCollider2D>());

            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            for (int p = 0; p < polygon.pathCount; p++)
            {
                Vector2[] path = polygon.GetPath(p);
                for (int i = 0; i < path.Length; i++)
                {
                    if (path[i].x < minX) minX = path[i].x;
                    if (path[i].x > maxX) maxX = path[i].x;
                    if (path[i].y < minY) minY = path[i].y;
                    if (path[i].y > maxY) maxY = path[i].y;
                }
            }

            // counter png is 64x32 px @32 ppu (2x1 units) but the opaque pixels span 32 px (1 unit).
            Assert.Less(maxX - minX, sprite.bounds.size.x * 0.75f, "collider hugs the opaque pixels, not the transparent margins");
            Assert.Greater(maxX - minX, sprite.bounds.size.x * 0.3f);
            Assert.LessOrEqual(maxY - minY, sprite.bounds.size.y * 1.05f);
        }

        [Test]
        public void EnsureColliders_TilemapChild_GetsTilemapCollider()
        {
            var gridGo = Track(new GameObject("TestGrid", typeof(Grid)));
            var env = Track(new GameObject(EnvironmentObstacles.ObjectName));
            env.transform.SetParent(gridGo.transform, false);
            var layerGo = new GameObject("Decor");
            layerGo.transform.SetParent(env.transform, false);
            layerGo.AddComponent<Tilemap>();

            Assert.AreEqual(1, EnvironmentObstacles.EnsureColliders(env));
            Assert.IsNotNull(layerGo.GetComponent<TilemapCollider2D>());
            Assert.AreEqual(0, EnvironmentObstacles.EnsureColliders(env));
        }

        [Test]
        public void Capture_EnvironmentSprite_BlocksCoveredCellLikeAWall()
        {
            var floorTile = Track(ScriptableObject.CreateInstance<Tile>());
            var gridGo = Track(new GameObject("TestGrid", typeof(Grid)));
            Tilemap floorMap = MakeLayer(gridGo, "Floor", false);
            for (int x = 0; x < 3; x++)
            {
                floorMap.SetTile(new Vector3Int(x, 0, 0), floorTile);
            }

            Sprite sprite = MakeSprite(4, 4, 4f, new Vector2(0.5f, 0.5f)); // 1 x 1 unit, centered
            var env = Track(new GameObject(EnvironmentObstacles.ObjectName));
            var crate = new GameObject("Crate");
            crate.transform.SetParent(env.transform, false);
            crate.transform.position = new Vector3(1.5f, 0.5f, 0f);
            var renderer = crate.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;

            MapSceneTiles tiles = MapSceneTiles.Capture();

            Assert.IsTrue(tiles.Valid);
            Assert.AreEqual(1, tiles.EnvironmentRootCount);
            Assert.AreEqual(1, tiles.EnvironmentColliderCount);
            Assert.IsNotNull(crate.GetComponent<BoxCollider2D>(), "runtime adds the collider when the scene has none");
            Assert.IsTrue(tiles.HasWall(1, 0), "the Environment sprite cell is treated like a wall cell");
            Assert.IsFalse(tiles.HasWall(0, 0));
            Assert.AreEqual(1, tiles.ObstacleCellCount);

            NavigationGrid grid = tiles.CreateNavigationGrid(null);
            Assert.IsTrue(grid.IsWalkable(0, 0));
            Assert.IsFalse(grid.IsWalkable(1, 0), "zombie pathfinding must avoid the Environment obstacle");
            Assert.IsTrue(grid.IsWalkable(2, 0));
        }

        [Test]
        public void Capture_EnvironmentImportedSprite_BlocksOnlyCellsCoveredByOpaquePixels()
        {
            var floorTile = Track(ScriptableObject.CreateInstance<Tile>());
            var gridGo = Track(new GameObject("TestGrid", typeof(Grid)));
            Tilemap floorMap = MakeLayer(gridGo, "Floor", false);
            for (int x = 0; x < 4; x++)
            {
                floorMap.SetTile(new Vector3Int(x, 0, 0), floorTile);
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(CounterSpritePath);
            Assert.IsNotNull(sprite);
            var env = Track(new GameObject(EnvironmentObstacles.ObjectName));
            var counter = new GameObject("Counter");
            counter.transform.SetParent(env.transform, false);
            // 2x1 sprite centred at (1.75, 0.5): the full sprite bounds span x [0.75, 2.75] and
            // would block cell 0; the opaque pixels span x [1.25, 2.25] and Unity's generated
            // physics shape hugs them (it can pad the outline by a pixel or two), so only cells
            // 1 and 2 are blocked and the transparent margins never reach cells 0 and 3.
            counter.transform.position = new Vector3(1.75f, 0.5f, 0f);
            var renderer = counter.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;

            MapSceneTiles tiles = MapSceneTiles.Capture();

            Assert.IsTrue(tiles.Valid);
            Assert.IsNotNull(counter.GetComponent<PolygonCollider2D>());
            Assert.IsFalse(tiles.HasWall(0, 0), "transparent margin of the sprite must not block cell 0");
            Assert.IsTrue(tiles.HasWall(1, 0), "opaque body covers part of cell 1");
            Assert.IsTrue(tiles.HasWall(2, 0), "opaque body covers part of cell 2");
            Assert.IsFalse(tiles.HasWall(3, 0), "transparent margin of the sprite must not block cell 3");
            Assert.AreEqual(2, tiles.ObstacleCellCount);

            NavigationGrid grid = tiles.CreateNavigationGrid(null);
            Assert.IsTrue(grid.IsWalkable(0, 0));
            Assert.IsFalse(grid.IsWalkable(1, 0));
            Assert.IsFalse(grid.IsWalkable(2, 0));
            Assert.IsTrue(grid.IsWalkable(3, 0));
        }

        [Test]
        public void HasWall_MixedWallLayer_OnlyBlocksTilesWithAColliderType()
        {
            var noColliderTile = Track(ScriptableObject.CreateInstance<Tile>());
            noColliderTile.colliderType = Tile.ColliderType.None;
            var wallTile = Track(ScriptableObject.CreateInstance<Tile>());
            wallTile.colliderType = Tile.ColliderType.Grid;

            var gridGo = Track(new GameObject("TestGrid", typeof(Grid)));
            Tilemap floorMap = MakeLayer(gridGo, "Floor", false);
            floorMap.SetTile(new Vector3Int(0, 0, 0), noColliderTile);
            floorMap.SetTile(new Vector3Int(1, 0, 0), noColliderTile);

            Tilemap wallMap = MakeLayer(gridGo, "EnvironmentWalls", true);
            wallMap.SetTile(new Vector3Int(0, 0, 0), noColliderTile);
            wallMap.SetTile(new Vector3Int(1, 0, 0), wallTile);

            MapSceneTiles tiles = MapSceneTiles.Capture();
            Assert.IsFalse(tiles.HasWall(0, 0), "a None-collider tile mixed into the wall layer does not block");
            Assert.IsTrue(tiles.HasWall(1, 0));
            Assert.IsTrue(tiles.IsOpenFloor(0, 0));
            Assert.IsFalse(tiles.IsOpenFloor(1, 0));
        }
    }
}
