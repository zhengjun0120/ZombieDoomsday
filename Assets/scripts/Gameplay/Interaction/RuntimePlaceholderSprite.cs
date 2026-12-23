// @trace DR-129 SYS-14
namespace ZombieDoomsday.Gameplay.Interaction
{
    using UnityEngine;

    /// <summary>Shared runtime-generated square sprite used when placeholder art is absent.</summary>
    public static class RuntimePlaceholderSprite
    {
        private static Sprite square;

        public static Sprite GetSquare()
        {
            if (square != null)
            {
                return square;
            }

            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "RuntimePlaceholderSquare"
            };
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            square = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            square.name = "RuntimePlaceholderSquare";
            return square;
        }
    }
}
