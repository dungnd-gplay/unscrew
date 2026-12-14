using System;
using System.Collections;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>
    /// One box (prefab Prefabs/Box). One unit is the width of the box.
    /// Replace the meshes and materials freely; the script only needs the holes, the lid and the list of painted renderers.
    /// </summary>
    public sealed class BoxView : MonoBehaviour
    {
        [Serializable]
        public struct Painted
        {
            public Renderer renderer;
            [Tooltip("Below 0 mixes the box color with black, above 0 with white")] [Range(-1, 1)] public float shade;
        }

        [Header("Objects")]
        [Tooltip("These get the color of the box")] [SerializeField] Painted[] painted;
        [Tooltip("Screws land here. Local up points at the camera")] [SerializeField] Transform[] holes;
        [Tooltip("Place it where it sits when the box is shut")] [SerializeField] Transform lid;

        [Header("Size, in box widths")]
        [SerializeField] float height = 1.08f;
        [Tooltip("Radius of a screw head after it landed")] [SerializeField] float screwRadius = 0.175f;

        [Header("Lid")]
        [SerializeField] float lidTime = 0.16f;
        [Tooltip("How far above the box the lid starts")] [SerializeField] float lidRise = 1.3f;

        Vector3 lidShut;
        public int Slot { get; set; }
        public int Arrived { get; set; }
        /// <summary>Ready: screws may land. Leaving: the lid is shut, so the next box may start to slide in.</summary>
        public bool Ready { get; set; }
        public bool Leaving { get; set; }
        public float Height => height;
        public float ScrewScale => screwRadius * transform.lossyScale.x / ProcMesh.HeadRadius;
        public Transform Hole(int i) => holes[i];

        public void Setup(Color color, int capacity)
        {
            var block = new MaterialPropertyBlock();
            foreach (Painted p in painted)
            {
                if (p.renderer == null) continue;
                block.SetColor(ToyMaterials.BaseColor, Color.Lerp(color, p.shade < 0 ? Color.black : Color.white, Mathf.Abs(p.shade)));
                p.renderer.SetPropertyBlock(block);
            }
            if (capacity != holes.Length) Rearrange(capacity);
            lidShut = lid.localPosition;
            lid.gameObject.SetActive(false);
        }

        /// <summary>The prefab shows three holes. A level with another capacity puts them on a circle of the same size.</summary>
        void Rearrange(int capacity)
        {
            Vector3 middle = Vector3.zero;
            foreach (Transform h in holes) middle += h.localPosition / holes.Length;
            float radius = capacity == 1 ? 0 : Vector3.Distance(middle, holes[0].localPosition);
            int old = holes.Length;
            for (int i = capacity; i < old; i++) holes[i].gameObject.SetActive(false);
            Array.Resize(ref holes, capacity);
            for (int i = 0; i < capacity; i++)
            {
                if (i >= old) holes[i] = Instantiate(holes[0], holes[0].parent);
                float a = (90f + 360f * i / capacity) * Mathf.Deg2Rad;
                holes[i].localPosition = middle + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius;
            }
        }

        public IEnumerator Shut(float speed)
        {
            lid.gameObject.SetActive(true);
            Vector3 open = lidShut + Vector3.up * lidRise;
            for (float t = 0; t < 1; t += Time.deltaTime / lidTime * speed)
            {
                lid.localPosition = Vector3.Lerp(open, lidShut, t * t);
                yield return null;
            }
            lid.localPosition = lidShut;
        }
    }
}
