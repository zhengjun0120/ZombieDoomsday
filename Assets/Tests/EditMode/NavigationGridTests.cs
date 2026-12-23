// @trace DR-116 DR-117 SYS-04
namespace ZombieDoomsday.EditModeTests
{
    using NUnit.Framework;
    using UnityEngine;
    using ZombieDoomsday.Gameplay.Navigation;

    public sealed class NavigationGridTests
    {
        [Test]
        public void WorldToCell_And_CellCenter_RoundTrip()
        {
            var grid = new NavigationGrid(4, 3, 10, 20, null);

            Assert.AreEqual(new Vector2Int(0, 0), grid.WorldToCell(new Vector2(10.2f, 20.9f)));
            Assert.AreEqual(new Vector2Int(2, 1), grid.WorldToCell(new Vector2(12.0f, 21.0f)));
            Assert.AreEqual(new Vector2(10.5f, 20.5f), grid.CellCenter(0, 0));
            Assert.AreEqual(new Vector2(13.5f, 22.5f), grid.CellCenter(3, 2));
        }

        [Test]
        public void Walkable_DefaultsFalse_AndFollowsProvidedBitmap()
        {
            var bitmap = new bool[4 * 3];
            bitmap[0] = true;
            bitmap[1] = true;
            var grid = new NavigationGrid(4, 3, 0, 0, bitmap);

            Assert.IsTrue(grid.IsWalkable(0, 0));
            Assert.IsTrue(grid.IsWalkable(1, 0));
            Assert.IsFalse(grid.IsWalkable(2, 0));
            Assert.IsFalse(grid.IsWalkable(5, 5), "out-of-bounds cells are never walkable");
            Assert.IsFalse(grid.IsWalkable(-1, 0));
        }

        [Test]
        public void SetWalkable_BumpsVersionOnlyOnRealChange()
        {
            var grid = new NavigationGrid(3, 3, 0, 0, null);
            int startVersion = grid.Version;

            Assert.IsFalse(grid.SetWalkable(1, 1, false), "already blocked: no change");
            Assert.AreEqual(startVersion, grid.Version);

            Assert.IsTrue(grid.SetWalkable(1, 1, true));
            Assert.AreEqual(startVersion + 1, grid.Version);
            Assert.IsTrue(grid.IsWalkable(1, 1));

            Assert.IsTrue(grid.SetWalkable(1, 1, false));
            Assert.AreEqual(startVersion + 2, grid.Version);
        }

        [Test]
        public void SetWalkable_OutOfBounds_IsIgnored()
        {
            var grid = new NavigationGrid(3, 3, 0, 0, null);
            int version = grid.Version;

            Assert.IsFalse(grid.SetWalkable(10, 10, true));
            Assert.IsFalse(grid.SetWalkable(-1, 0, true));
            Assert.AreEqual(version, grid.Version);
            Assert.AreEqual(3, grid.Width);
            Assert.AreEqual(3, grid.Height);
        }
    }
}
