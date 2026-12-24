// @trace DR-98 DR-106 DR-107 DR-108 DR-127 SYS-05 SYS-07
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Map;

    public sealed class MapLayoutTests
    {
        private const int Width = 48;
        private const int Height = 16;
        private const int OriginX = -16;
        private const int OriginY = -8;

        private static Vector2Int[] SeedDoorCells()
        {
            return new[] { new Vector2Int(12, -1), new Vector2Int(12, 0) };
        }

        private static Vector2Int[] SeedHatchExits()
        {
            return new[] { new Vector2Int(-13, 2), new Vector2Int(-13, -3), new Vector2Int(29, 2), new Vector2Int(29, -3) };
        }

        private static bool IsWalkable(bool[] walkable, int worldX, int worldY)
        {
            int ix = worldX - OriginX;
            int iy = worldY - OriginY;
            return walkable[iy * Width + ix];
        }

        [Test]
        public void Rooms_And_WallBand_MatchLayout()
        {
            Assert.IsTrue(MapLayout.IsRoomA(-12, -6));
            Assert.IsTrue(MapLayout.IsRoomA(11, 5));
            Assert.IsFalse(MapLayout.IsRoomA(12, 0));
            Assert.IsTrue(MapLayout.IsRoomB(13, -6));
            Assert.IsTrue(MapLayout.IsRoomB(28, 5));
            Assert.IsFalse(MapLayout.IsRoomB(29, 0));
            Assert.IsTrue(MapLayout.IsWallBandCell(-13, 0));
            Assert.IsTrue(MapLayout.IsWallBandCell(29, 0));
            Assert.IsFalse(MapLayout.IsWallBandCell(-14, 0));
        }

        [Test]
        public void HatchOutward_IsDerivedFromAdjacentRoom()
        {
            Vector2Int outward;
            Assert.IsTrue(MapLayout.TryGetHatchOutward(new Vector2Int(-13, 2), out outward));
            Assert.AreEqual(new Vector2Int(-1, 0), outward, "west-wall hatch points outward to the west");
            Assert.IsTrue(MapLayout.TryGetHatchOutward(new Vector2Int(29, 2), out outward));
            Assert.AreEqual(new Vector2Int(1, 0), outward, "east-wall hatch points outward to the east");
            Assert.IsTrue(MapLayout.TryGetHatchOutward(new Vector2Int(0, 6), out outward));
            Assert.AreEqual(new Vector2Int(0, 1), outward, "north-wall hatch points upward");
            Assert.IsFalse(MapLayout.TryGetHatchOutward(new Vector2Int(0, 0), out outward), "inside a room there is no outward side");
        }

        [Test]
        public void Walkable_RoomsAndPocketsOpen_DoorsHatchesAndWallsClosed()
        {
            bool[] walkable = MapLayout.ComputeInitialWalkable(Width, Height, OriginX, OriginY, SeedDoorCells(), SeedHatchExits());

            Assert.IsTrue(IsWalkable(walkable, 0, 0), "room A floor");
            Assert.IsTrue(IsWalkable(walkable, 20, 0), "room B floor");
            Assert.IsTrue(IsWalkable(walkable, -14, 2), "west hatch pocket");
            Assert.IsTrue(IsWalkable(walkable, -15, 3), "west hatch pocket outer corner");
            Assert.IsTrue(IsWalkable(walkable, 31, 2), "east hatch pocket");
            Assert.IsFalse(IsWalkable(walkable, -13, 2), "hatch exit cell starts blocked");
            Assert.IsFalse(IsWalkable(walkable, 12, 0), "door cell starts blocked");
            Assert.IsFalse(IsWalkable(walkable, -13, 0), "plain wall cell");
            Assert.IsFalse(IsWalkable(walkable, 0, 7), "outside the room / wall band");
        }

        [Test]
        public void WallAndFloorClassification_UsesEntries()
        {
            Vector2Int[] doors = SeedDoorCells();
            Vector2Int[] exits = SeedHatchExits();

            Assert.IsTrue(MapLayout.IsWallCell(-13, 0, doors, exits), "plain wall");
            Assert.IsFalse(MapLayout.IsWallCell(-13, 2, doors, exits), "hatch exit is carved out of the wall");
            Assert.IsFalse(MapLayout.IsWallCell(12, 0, doors, exits), "door cell is carved out of the wall");
            Assert.IsFalse(MapLayout.IsWallCell(-14, 2, doors, exits), "pocket outside the wall is not wall");
            Assert.IsTrue(MapLayout.IsFloorCell(12, -1, doors, exits), "door cell has floor");
            Assert.IsTrue(MapLayout.IsFloorCell(29, 2, doors, exits), "hatch cell has floor");
            Assert.IsTrue(MapLayout.IsFloorCell(-14, 2, doors, exits), "pocket has floor");
        }

        [Test]
        public void AddingAHatch_MakesItsPocketWalkable()
        {
            bool[] withoutHatch = MapLayout.ComputeInitialWalkable(Width, Height, OriginX, OriginY, SeedDoorCells(), new Vector2Int[0]);
            Assert.IsFalse(IsWalkable(withoutHatch, -14, 2), "no hatch: no pocket");

            bool[] withHatch = MapLayout.ComputeInitialWalkable(Width, Height, OriginX, OriginY, SeedDoorCells(), new[] { new Vector2Int(-13, 2) });
            Assert.IsTrue(IsWalkable(withHatch, -14, 2), "hatch entry opens its pocket");
            Assert.IsFalse(IsWalkable(withHatch, -13, 2), "hatch exit itself stays blocked until boards fall");
        }

        [Test]
        public void PocketWarnings_CatchPartitionWall_AndOutOfGridNorthHatch()
        {
            Vector2Int outward;
            Assert.IsTrue(MapLayout.TryGetHatchOutward(new Vector2Int(12, 3), out outward));
            Assert.IsTrue(MapLayout.PocketOverlapsRoom(new Vector2Int(12, 3), outward), "hatch on the partition wall would open into room B");

            Assert.IsTrue(MapLayout.TryGetHatchOutward(new Vector2Int(-13, 2), out outward));
            Assert.IsFalse(MapLayout.PocketOverlapsRoom(new Vector2Int(-13, 2), outward), "outer west wall pocket does not overlap a room");

            Vector2Int northOut;
            Assert.IsTrue(MapLayout.TryGetHatchOutward(new Vector2Int(0, 6), out northOut));
            Assert.IsFalse(MapLayout.PocketFitsGrid(new Vector2Int(0, 6), northOut, OriginX, OriginY, Width, Height), "north pocket needs rows outside the grid");

            Vector2Int eastOut;
            Assert.IsTrue(MapLayout.TryGetHatchOutward(new Vector2Int(29, 2), out eastOut));
            Assert.IsTrue(MapLayout.PocketFitsGrid(new Vector2Int(29, 2), eastOut, OriginX, OriginY, Width, Height), "east pocket fits");
        }

        [Test]
        public void DoorCells_FromColliderBounds_MatchCoveredWorldCells()
        {
            Vector2Int[] cells;
            string error;

            // Door marker: centre (12.5, 0) with a 1x2 collider -> bounds [12,13] x [-1,1].
            Assert.IsTrue(MapLayout.TryGetDoorCells(new Rect(12f, -1f, 1f, 2f), out cells, out error), error);
            Assert.AreEqual(2, cells.Length);
            Assert.AreEqual(new Vector2Int(12, -1), cells[0]);
            Assert.AreEqual(new Vector2Int(12, 0), cells[1]);

            // Wide 2x1 doorway: bounds [3,5] x [0,1] -> cells (3,0), (4,0).
            Assert.IsTrue(MapLayout.TryGetDoorCells(new Rect(3f, 0f, 2f, 1f), out cells, out error), error);
            Assert.AreEqual(2, cells.Length);
            Assert.AreEqual(new Vector2Int(3, 0), cells[0]);
            Assert.AreEqual(new Vector2Int(4, 0), cells[1]);

            // 2x2 double doorway -> row-major order (y ascending, then x ascending).
            Assert.IsTrue(MapLayout.TryGetDoorCells(new Rect(-1f, 4f, 2f, 2f), out cells, out error), error);
            Assert.AreEqual(4, cells.Length);
            Assert.AreEqual(new Vector2Int(-1, 4), cells[0]);
            Assert.AreEqual(new Vector2Int(0, 4), cells[1]);
            Assert.AreEqual(new Vector2Int(-1, 5), cells[2]);
            Assert.AreEqual(new Vector2Int(0, 5), cells[3]);
        }

        [Test]
        public void DoorCells_UnalignedOrInvalid_Fail()
        {
            Vector2Int[] cells;
            string error;

            Assert.IsFalse(MapLayout.TryGetDoorCells(new Rect(12.3f, -1f, 1f, 2f), out cells, out error), "unaligned collider must be rejected");
            StringAssert.Contains("not aligned", error);

            Assert.IsFalse(MapLayout.TryGetDoorCells(new Rect(0f, 0f, 0f, 2f), out cells, out error), "empty collider must be rejected");

            Assert.IsFalse(MapLayout.TryGetDoorCells(new Rect(0f, 0f, 5f, 4f), out cells, out error), "20 cells exceeds the door limit");
            StringAssert.Contains("max", error);
        }
    }
}
