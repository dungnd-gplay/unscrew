using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>
    /// Turns a UI rectangle into a place in front of the camera. This is how the 3D shelf, the tray and the model
    /// follow the "Area" rectangles of the HUD: move a rectangle with the Rect Tool and the 3D part goes with it.
    /// </summary>
    public static class ScreenArea
    {
        static readonly Vector3[] Corners = new Vector3[4];

        /// <summary>The rectangle as a fraction of the screen (0..1, y up). False while the canvas has no size yet.</summary>
        public static bool Viewport(RectTransform area, out Rect result)
        {
            result = default;
            if (area == null) return false;
            Canvas canvas = area.GetComponentInParent<Canvas>(true);
            if (canvas == null) return false;
            var root = (RectTransform)canvas.rootCanvas.transform;
            Rect full = root.rect;
            if (full.width < 1 || full.height < 1 || Mathf.Approximately(root.lossyScale.x, 0)) return false;
            area.GetWorldCorners(Corners);
            Vector2 min = root.InverseTransformPoint(Corners[0]), max = root.InverseTransformPoint(Corners[2]);
            result = Rect.MinMaxRect((min.x - full.xMin) / full.width, (min.y - full.yMin) / full.height,
                (max.x - full.xMin) / full.width, (max.y - full.yMin) / full.height);
            return true;
        }

        /// <summary>Size of the rectangle in world units at a distance from the camera.</summary>
        public static Vector2 SizeAt(Camera cam, Rect viewport, float distance)
        {
            float height = 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            return new Vector2(height * cam.aspect * viewport.width, height * viewport.height);
        }

        public static Vector3 CenterAt(Camera cam, Rect viewport, float distance)
        {
            float height = 2f * distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector2 c = viewport.center - Vector2.one * 0.5f;
            Transform t = cam.transform;
            return t.position + t.rotation * new Vector3(c.x * height * cam.aspect, c.y * height, distance);
        }
    }
}
