using System.Collections;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>Small helpers shared by the screens.</summary>
    public static class UiKit
    {
        /// <summary>Scales in from zero and overshoots a little.</summary>
        public static IEnumerator Pop(Transform t, float time)
        {
            for (float k = 0; k < 1; k += Time.unscaledDeltaTime / Mathf.Max(0.01f, time))
            {
                float u = k - 1;
                t.localScale = Vector3.one * Mathf.Max(0.01f, 1 + 2.4f * u * u * u + 1.4f * u * u);
                yield return null;
            }
            t.localScale = Vector3.one;
        }
    }
}
