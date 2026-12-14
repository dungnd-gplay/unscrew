using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>
    /// The row of box slots. Boxes are 3D so that screws can really land in them.
    /// The row fills the "Box Area" rectangle of the HUD, also in edit mode.
    /// </summary>
    public sealed class BoxBarView : LiveLayout
    {
        [Header("Where")]
        [SerializeField] Camera cam;
        [Tooltip("UI rectangle to fill. Move or resize that one, not this object")] [SerializeField] RectTransform area;
        [Tooltip("Distance from the camera. Must be closer than any model")] [SerializeField] float distance = 4f;

        [Header("Objects")]
        [SerializeField] BoxView boxPrefab;
        [Tooltip("From left to right. A level with more slots copies the last one")] [SerializeField] Transform[] slots;

        [Header("Size")]
        [Tooltip("Width of a box compared to its share of the row")] [Range(0.3f, 1f)] [SerializeField] float boxFill = 0.88f;

        [Header("Motion")]
        [SerializeField] float slideInTime = 0.24f;
        [Tooltip("How far right a new box starts, in row widths")] [SerializeField] float slideInFrom = 1.25f;
        [SerializeField] float leaveTime = 0.24f;
        [Tooltip("How far up a full box flies, in box heights")] [SerializeField] float leaveRise = 2.9f;
        [Tooltip("How much a leaving box swells on the way")] [SerializeField] float leavePulse = 0.12f;
        [Tooltip("Extra speed for each box that waits in the same slot, when the player is faster than the animation")] [SerializeField] float catchUp = 0.7f;

        readonly Dictionary<int, BoxView> boxes = new Dictionary<int, BoxView>();
        BoxView[] lastInSlot = new BoxView[0];
        int[] waiting = new int[0];
        int slotCount, capacity, running;
        float boxWidth = 0.28f, rowWidth = 1.3f;

        public bool Busy => running > 0;
        public BoxView Get(int box) => boxes[box];

        public void Build(int count, int boxCapacity)
        {
            Clear();
            slotCount = count;
            capacity = boxCapacity;
            lastInSlot = new BoxView[count];
            waiting = new int[count];
            for (int i = slots.Length; i < count; i++)
            {
                Array.Resize(ref slots, i + 1);
                slots[i] = Instantiate(slots[i - 1], slots[i - 1].parent);
                slots[i].name = "Slot " + (i + 1);
            }
            for (int i = 0; i < slots.Length; i++) slots[i].gameObject.SetActive(i < count);
            Layout();
        }

        public void Clear()
        {
            StopAllCoroutines();
            foreach (BoxView b in boxes.Values) if (b != null) Destroy(b.gameObject);
            boxes.Clear();
            running = 0;
        }

        protected override void Layout()
        {
            if (cam == null || slots == null || slots.Length == 0 || !ScreenArea.Viewport(area, out Rect view)) return;
            int count = slotCount > 0 ? slotCount : slots.Length;
            Vector2 size = ScreenArea.SizeAt(cam, view, distance);
            rowWidth = size.x;
            float height = boxPrefab != null ? boxPrefab.Height : 1f;
            boxWidth = Mathf.Min(size.x / count * boxFill, size.y / height);
            transform.SetPositionAndRotation(ScreenArea.CenterAt(cam, view, distance), cam.transform.rotation);
            for (int i = 0; i < count && i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                slots[i].localPosition = new Vector3(((i + 0.5f) / count - 0.5f) * size.x, 0, 0);
                slots[i].localRotation = Quaternion.identity;
                slots[i].localScale = Vector3.one * boxWidth;
            }
        }

        public void Open(int slot, int box, Color color)
        {
            BoxView view = Instantiate(boxPrefab, slots[slot], false);
            view.name = "Box " + box;
            view.Slot = slot;
            view.Setup(color, capacity);
            view.transform.localPosition = Vector3.right * (slideInFrom * rowWidth / boxWidth);
            view.gameObject.SetActive(false);

            BoxView previous = lastInSlot[slot];
            lastInSlot[slot] = view;
            boxes[box] = view;
            waiting[slot]++;
            StartCoroutine(Track(SlideIn(view, previous)));
        }

        public void Fill(int box) => StartCoroutine(Track(ShutAndLeave(boxes[box], box)));

        /// <summary>Fast players get ahead of the boxes; a slot with boxes in line moves quicker to catch up.</summary>
        float Speed(int slot) => 1f + catchUp * Mathf.Max(0, waiting[slot] - 1);

        IEnumerator Track(IEnumerator job)
        {
            running++;
            yield return job;
            running--;
        }

        IEnumerator SlideIn(BoxView view, BoxView previous)
        {
            while (previous != null && !previous.Leaving) yield return null;
            Vector3 from = view.transform.localPosition;
            view.gameObject.SetActive(true);
            for (float t = 0; t < 1; t += Time.deltaTime / slideInTime * Speed(view.Slot))
            {
                view.transform.localPosition = from * ((1 - t) * (1 - t) * (1 - t));
                yield return null;
            }
            view.transform.localPosition = Vector3.zero;
            view.Ready = true;
            waiting[view.Slot]--;
        }

        IEnumerator ShutAndLeave(BoxView view, int box)
        {
            while (view.Arrived < capacity) yield return null;
            yield return view.Shut(Speed(view.Slot));
            FeedbackService.BoxClosed();
            view.Leaving = true;
            for (float t = 0; t < 1; t += Time.deltaTime / leaveTime)
            {
                view.transform.localPosition = Vector3.up * (t * t * leaveRise * view.Height);
                view.transform.localScale = Vector3.one * (1 + leavePulse * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            boxes.Remove(box);
            Destroy(view.gameObject);
        }
    }
}
