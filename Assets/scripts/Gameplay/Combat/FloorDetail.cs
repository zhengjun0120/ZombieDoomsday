namespace ZombieDoomsday.Gameplay.Combat
{
    using UnityEngine;

    // A single point-filtered, non-interactive overlay below the wall layer.
    // It follows the authored tilemaps without changing any tile or collider.
    public sealed class FloorDetail : MonoBehaviour
    {
        private Texture2D texture;
        private Sprite sprite;
        private const int Ppu = 16;

        internal static void Draw(MapSceneTiles map, Transform parent)
        {
            // Chunk large maps so even widely separated rooms need no oversized texture.
            const int chunk = 64;
            var random = new System.Random(408);
            for (int y = 0; y < map.Height; y += chunk)
            for (int x = 0; x < map.Width; x += chunk)
            {
                int w = Mathf.Min(chunk, map.Width - x);
                int h = Mathf.Min(chunk, map.Height - y);
                var layer = new GameObject("Floor wear").AddComponent<FloorDetail>();
                layer.transform.SetParent(parent, false);
                layer.Paint(map, map.OriginX+x, map.OriginY+y, w, h, random);
            }
        }

        private void Paint(MapSceneTiles map, int ox, int oy, int width, int height, System.Random random)
        {
            int stride = width * Ppu;
            var pixels = new Color32[stride * height * Ppu];
            var dark = new Color32(12, 12, 25, 95);
            var chip = new Color32(201, 193, 163, 48);
            for (int row = 0; row < height; row++)
            for (int col = 0; col < width; col++)
            {
                int x = ox + col;
                int y = oy + row;
                if (!map.IsOpenFloor(x, y)) continue;
                int start = row * Ppu * stride + col * Ppu;
                bool top = map.HasWall(x, y+1);
                bool left = map.HasWall(x-1, y);
                bool right = map.HasWall(x+1, y);
                bool bottom = map.HasWall(x, y-1);
                int shade = random.Next(0, 21);
                for (int v = 0; v < Ppu; v++)
                for (int u = 0; u < Ppu; u++)
                {
                    int shadow = top ? Mathf.Max(0, (v-10)*22) : 0;
                    if (left && u < 3) shadow = Mathf.Max(shadow, (3-u)*27);
                    if (right && u >= 14) shadow = Mathf.Max(shadow, (u-13)*25);
                    if (bottom && v == 0) shadow = Mathf.Max(shadow, 50);
                    pixels[start + v*stride + u] = new Color32(7, 9, 23, (byte)(shade + shadow));
                }

                if (random.Next(8) == 0)
                {
                    int u = random.Next(4, 12);
                    int length = random.Next(9, 15);
                    for (int v = 1; v < length; v++)
                    {
                        u = Mathf.Clamp(u + random.Next(-1, 2), 1, 14);
                        pixels[start + v*stride + u] = dark;
                        if (random.Next(5) == 0) pixels[start + v*stride + u + 1] = chip;
                    }
                }

                int grit = left || right || top || bottom ? 13 : random.Next(0, 4);
                for (int i = 0; i < grit; i++)
                {
                    int u = random.Next(1, 15);
                    int v = random.Next(1, 15);
                    if (top) v = 14 - v/2;
                    else if (left) u /= 2;
                    else if (right) u = 15 - u/2;
                    int index = start + v*stride + u;
                    pixels[index] = dark;
                    if (random.Next(2) == 0) pixels[index + stride] = chip;
                }
            }
            texture = new Texture2D(stride, height*Ppu, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            sprite = Sprite.Create(texture, new Rect(0, 0, stride, height*Ppu), Vector2.zero, Ppu, 0, SpriteMeshType.FullRect);
            transform.position = new Vector3(ox, oy, 0f);
            var renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = -9;
        }

        private void OnDestroy()
        {
            if (sprite != null) Destroy(sprite);
            if (texture != null) Destroy(texture);
        }
    }
}
