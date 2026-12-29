namespace ZombieDoomsday.Menu
{
    using UnityEngine;
    using UnityEngine.UI;

    // One UI mesh for the drifting sparks, snapped to the background's pixel grid.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MenuEmbers : MaskableGraphic
    {
        private const int Count = 42;
        private readonly Vector3[] seeds = new Vector3[Count];

        protected override void OnEnable()
        {
            useLegacyMeshGeneration = false;
            base.OnEnable();
            var random = new System.Random(17);
            for (int i = 0; i < Count; ++i)
            {
                seeds[i] = new Vector3((float)random.NextDouble(), (float)random.NextDouble(), random.Next(8, 19));
            }
        }

        private void Update()
        {
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = rectTransform.rect;
            float pixel = area.height / 360f;
            for (int i = 0; i < Count; ++i)
            {
                var seed = seeds[i];
                float age = Mathf.Repeat(seed.y + Time.unscaledTime / seed.z, 1f);
                float x = Mathf.Round((seed.x * area.width + 24f * Mathf.Sin(age * 8f + i)) / pixel) * pixel + area.xMin;
                float y = Mathf.Round(age * 360f) * pixel + area.yMin;
                float w = i % 4 == 0 ? pixel * 2 : pixel;
                Color tint = i % 3 == 0 ? new Color(1f, 0.65f, 0.2f) : new Color(1f, 0.27f, 0.12f);
                tint.a = Mathf.Sin(age * Mathf.PI) * 0.8f;
                int start = mesh.currentVertCount;
                mesh.AddVert(new Vector3(x, y), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x, y + pixel), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x + w, y + pixel), tint, Vector2.zero);
                mesh.AddVert(new Vector3(x + w, y), tint, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
}
