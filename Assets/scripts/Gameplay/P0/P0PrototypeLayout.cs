namespace ZombieDoomsday.Gameplay.P0
{
    using UnityEngine;

    /// <summary>
    /// Fixed room layout shared by the P0 scene builder and the runtime runner.
    /// Floor cells are 0..15 by 0..9; the wall ring sits one tile outside that area.
    /// </summary>
    public static class P0PrototypeLayout
    {
        public const int FloorWidth = 16;
        public const int FloorHeight = 10;

        public static readonly Rect InteriorBounds = new Rect(0f, 0f, FloorWidth, FloorHeight);
        public static readonly Vector2 RoomCenter = new Vector2(FloorWidth * 0.5f, FloorHeight * 0.5f);
        public static readonly Vector2 PlayerStart = RoomCenter;

        public static readonly Vector2[] ZombieSpawns =
        {
            new Vector2(2f, 2f),
            new Vector2(14f, 2f),
            new Vector2(2f, 8f),
            new Vector2(14f, 8f),
        };
    }
}
