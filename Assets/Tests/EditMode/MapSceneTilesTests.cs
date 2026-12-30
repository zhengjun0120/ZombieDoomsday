// @trace DR-115 DR-116 SYS-04 SYS-05
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEngine;
    using UnityEngine.Tilemaps;
    using ZombieDoomsday.Gameplay.Combat;
    using ZombieDoomsday.Gameplay.Navigation;

    public sealed class MapSceneTilesTests
    {
        private GameObject gridGo;
        private Tile tile;

        [SetUp]
        public void SetUp()
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            gridGo = new GameObject("TestGrid", typeof(Grid));
        }

        [TearDown]
        public void TearDown()
        {
            if (gridGo != null)
            {
                Object.DestroyImmediate(gridGo);
            }

            if (tile != null)
            {
                Object.DestroyImmediate(tile);
            }
        }

        private Tilemap MakeLayer(string name, params int[] xyPairs)
        {
            var layerGo = new GameObject(name);
            layerGo.transform.SetParent(gridGo.transform, false);
            var map = layerGo.AddComponent<Tilemap>();
            for (int i = 0; i + 1 < xyPairs.Length; i += 2)
            {
                map.SetTile(new Vector3Int(xyPairs[i], xyPairs[i + 1], 0), tile);
            }

            return map;
        }

        [Test]
        public void CreateNavigationGrid_WallTilePaintedOverFloor_BlocksTheCell()
        {
            MakeLayer("Floor", 0, 0, 1, 0, 2, 0);
            MakeLayer("Walls", 1, 0);

            MapSceneTiles tiles = MapSceneTiles.Capture();
            Assert.IsTrue(tiles.Valid);
            NavigationGrid grid = tiles.CreateNavigationGrid(null);

            Assert.AreEqual(3, grid.Width);
            Assert.AreEqual(1, grid.Height);
            Assert.IsTrue(grid.IsWalkable(0, 0));
            Assert.IsFalse(grid.IsWalkable(1, 0), "a wall tile on top of a floor tile must block navigation");
            Assert.IsTrue(grid.IsWalkable(2, 0));
        }

        [Test]
        public void CreateNavigationGrid_WallColumn_SplitsTheRoom()
        {
            MakeLayer("Floor", 0, 0, 1, 0, 2, 0, 0, 1, 1, 1, 2, 1);
            MakeLayer("Walls", 1, 0, 1, 1);

            MapSceneTiles tiles = MapSceneTiles.Capture();
            NavigationGrid grid = tiles.CreateNavigationGrid(null);

            Assert.IsFalse(grid.IsWalkable(1, 0));
            Assert.IsFalse(grid.IsWalkable(1, 1));
            Assert.IsTrue(grid.IsWalkable(0, 0));
            Assert.IsTrue(grid.IsWalkable(2, 1));
        }

        [Test]
        public void CreateNavigationGrid_BlockedCells_CanBeReopenedWhenDoorOpens()
        {
            MakeLayer("Floor", 0, 0, 1, 0, 2, 0);
            MapSceneTiles tiles = MapSceneTiles.Capture();
            NavigationGrid grid = tiles.CreateNavigationGrid(new[] { new Vector2Int(1, 0) });

            Assert.IsFalse(grid.IsWalkable(1, 0), "door / hatch exit cells start blocked");
            Assert.IsTrue(grid.SetWalkable(1, 0, true), "opening the door makes the gap walkable again");
            Assert.IsTrue(grid.IsWalkable(1, 0));
        }

        [Test]
        public void HasWall_OnlyReportsWallLayerCells()
        {
            MakeLayer("Floor", 0, 0, 1, 0, 2, 0);
            MakeLayer("Walls", 1, 0);

            MapSceneTiles tiles = MapSceneTiles.Capture();
            Assert.IsTrue(tiles.HasFloor(0, 0));
            Assert.IsFalse(tiles.HasWall(0, 0));
            Assert.IsTrue(tiles.HasWall(1, 0));
            Assert.IsFalse(tiles.IsOpenFloor(1, 0), "floor under a wall tile is not open floor");
            Assert.IsTrue(tiles.IsOpenFloor(0, 0));
        }

        [Test]
        public void BloodDecalLayer_IsIgnoredByNavigationCapture()
        {
            MakeLayer("Floor", 0, 0, 1, 0, 2, 0);
            MakeLayer("Walls", 1, 0);
            MakeLayer("Blood", 2, 0, 5, 5);

            MapSceneTiles tiles = MapSceneTiles.Capture();
            Assert.IsTrue(tiles.Valid);
            NavigationGrid grid = tiles.CreateNavigationGrid(null);

            Assert.AreEqual(3, grid.Width, "decal tiles outside the floor must not expand the navigation grid");
            Assert.AreEqual(1, grid.Height);
            Assert.IsFalse(tiles.HasFloor(5, 5), "blood decal tiles are not floor");
            Assert.IsTrue(grid.IsWalkable(2, 0), "blood painted on a floor cell never blocks walking");
        }

        [Test]
        public void HasWall_WallLayerOffsetFromGrid_SamplesInWallCellSpace()
        {
            MakeLayer("Floor", 0, 0, 1, 0, 2, 0, 0, 1, 1, 1, 2, 1, 0, 2, 1, 2, 2, 2);
            Tilemap walls = MakeLayer("Walls", 1, 2);
            walls.transform.localPosition = new Vector3(0f, -1f, 0f);

            MapSceneTiles tiles = MapSceneTiles.Capture();

            Assert.IsTrue(tiles.HasWall(1, 1), "wall painted at cell (1,2) shifted down 1 blocks world cell (1,1)");
            Assert.IsFalse(tiles.HasWall(1, 2), "world cell (1,2) is not covered by the shifted wall layer");
            Assert.IsTrue(tiles.HasFloor(1, 1));
            Assert.IsFalse(tiles.IsOpenFloor(1, 1));
        }
    }
}
