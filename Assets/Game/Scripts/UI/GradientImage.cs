using UnityEngine;
using UnityEngine.UI;

namespace Unscrew.Game
{
    /// <summary>Background that blends from one color at the top to another at the bottom.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GradientImage : MaskableGraphic
    {
        [SerializeField] Color top = Color.white;
        [SerializeField] Color bottom = Color.gray;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            // Steps in between, because the screen blends colors in linear space and the picker shows sRGB.
            const int steps = 12;
            Rect r = GetPixelAdjustedRect();
            vh.Clear();
            for (int i = 0; i <= steps; i++)
            {
                float k = i / (float)steps, y = Mathf.Lerp(r.yMin, r.yMax, k);
                Color32 c = Color.Lerp(bottom, top, k) * color;
                vh.AddVert(new Vector3(r.xMin, y), c, new Vector2(0, k));
                vh.AddVert(new Vector3(r.xMax, y), c, new Vector2(1, k));
                if (i == 0) continue;
                int v = i * 2;
                vh.AddTriangle(v - 2, v, v + 1);
                vh.AddTriangle(v - 2, v + 1, v - 1);
            }
        }
    }
}
