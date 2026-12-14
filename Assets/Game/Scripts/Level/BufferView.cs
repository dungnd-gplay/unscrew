using System;
using System.Collections;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>
    /// The screw tray, plus the two points where screws vanish (side tray and basket).
    /// The tray fills the "Tray Area" rectangle of the HUD at full capacity; the points sit on the HUD icons.
    /// </summary>
    public sealed class BufferView : LiveLayout
    {
        [Header("Where")]
        [SerializeField] Camera cam;
        [Tooltip("UI rectangle to fill. Move or resize that one, not this object")] [SerializeField] RectTransform area;
        [SerializeField] RectTransform sideTrayIcon;
        [SerializeField] RectTransform basketIcon;
        [Tooltip("Distance from the camera. Must be closer than any model")] [SerializeField] float distance = 4f;

        [Header("Objects")]
        [Tooltip("Stretched to the size of the tray. One unit wide and high")] [SerializeField] Transform plate;
        [Tooltip("From left to right. A level with a bigger tray copies the last one")] [SerializeField] Transform[] holes;
        [SerializeField] Transform sideTray;
        [SerializeField] Transform basket;

        [Header("Size")]
        [Tooltip("Hole diameter compared to the height of the area")] [Range(0.2f, 1f)] [SerializeField] float holeSize = 0.74f;
        [Tooltip("Screw head radius compared to the hole diameter")] [Range(0.1f, 0.7f)] [SerializeField] float screwSize = 0.43f;
        [Tooltip("Number of holes shown while the game is not running")] [SerializeField] int previewHoles = 5;

        [Header("Effects")]
        [SerializeField] float growTime = 0.25f;
        [Tooltip("The last empty hole blinks in this color")] [SerializeField] Color warningColor = new Color(1f, 0.55f, 0.1f);
        [SerializeField] float warningSpeed = 9f;

        int capacity, max;
        float grow = 1;
        bool warn;
        MaterialPropertyBlock block;

        public float ScrewScale => holes[0].parent.lossyScale.x * CurrentHole * screwSize / ProcMesh.HeadRadius;
        public Transform SideTray => sideTray;
        public Transform Basket => basket;
        public Transform Hole(int i) => holes[i];
        float CurrentHole { get; set; } = 0.086f;

        public void Build(int startCapacity, int maxCapacity)
        {
            Clear();
            capacity = startCapacity;
            max = maxCapacity;
            for (int i = holes.Length; i < max; i++)
            {
                Array.Resize(ref holes, i + 1);
                holes[i] = Instantiate(holes[i - 1], holes[i - 1].parent);
                holes[i].name = "Hole " + (i + 1);
            }
            Layout();
        }

        public void Clear()
        {
            StopAllCoroutines();
            grow = 1;
            SetWarning(false);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (warn) Blink();
        }

        protected override void Layout()
        {
            if (cam == null || plate == null || holes == null || holes.Length == 0 || !ScreenArea.Viewport(area, out Rect view)) return;
            int all = max > 0 ? max : holes.Length, shown = capacity > 0 ? capacity : Mathf.Clamp(previewHoles, 1, all);
            Vector2 size = ScreenArea.SizeAt(cam, view, distance);
            transform.SetPositionAndRotation(ScreenArea.CenterAt(cam, view, distance), cam.transform.rotation);
            float step = size.x * 0.975f / all;
            CurrentHole = Mathf.Min(size.y * holeSize, step * 0.86f);
            for (int i = 0; i < holes.Length; i++)
            {
                if (holes[i] == null) continue;
                if (holes[i].gameObject.activeSelf != i < shown) holes[i].gameObject.SetActive(i < shown);
                holes[i].localPosition = new Vector3((i + 0.5f - shown * 0.5f) * step, 0, 0);
                holes[i].localRotation = Quaternion.Euler(-90, 0, 0); // screw heads look at the camera
                holes[i].localScale = Vector3.one * (CurrentHole * (i == shown - 1 ? Mathf.Max(0.01f, grow) : 1f));
            }
            plate.localScale = new Vector3(size.x * shown / all, size.y, 1);
            Pin(sideTray, sideTrayIcon);
            Pin(basket, basketIcon);
        }

        void Pin(Transform point, RectTransform icon)
        {
            if (point == null || !ScreenArea.Viewport(icon, out Rect r)) return;
            point.SetPositionAndRotation(ScreenArea.CenterAt(cam, r, distance), cam.transform.rotation * Quaternion.Euler(-90, 0, 0));
        }

        public void Expand(int newCapacity)
        {
            capacity = newCapacity;
            StartCoroutine(Grow());
        }

        IEnumerator Grow()
        {
            for (grow = 0; grow < 1; grow += Time.deltaTime / growTime) yield return null;
            grow = 1;
        }

        public int WarningHole { get; set; }

        /// <summary>The last hole blinks while only one is empty.</summary>
        public void SetWarning(bool on)
        {
            warn = on;
            if (!on) foreach (Transform h in holes) Paint(h, null);
        }

        void Blink()
        {
            block ??= new MaterialPropertyBlock();
            block.SetColor(ToyMaterials.FlashColor, warningColor);
            block.SetFloat(ToyMaterials.Flash, 0.5f + 0.5f * Mathf.Sin(Time.time * warningSpeed));
            for (int i = 0; i < capacity; i++) Paint(holes[i], i == WarningHole ? block : null);
        }

        /// <summary>Only the hole itself: a screw lying in it is a child too.</summary>
        static void Paint(Transform hole, MaterialPropertyBlock with)
        {
            foreach (Transform t in hole)
                if (!t.TryGetComponent(out ScrewView _) && t.TryGetComponent(out Renderer r)) r.SetPropertyBlock(with);
        }
    }
}
