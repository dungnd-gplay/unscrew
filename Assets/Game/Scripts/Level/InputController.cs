using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Unscrew.Game
{
    /// <summary>Turns touches or the mouse into tap, rotate and pinch. Knows nothing about the rules.</summary>
    public sealed class InputController : MonoBehaviour
    {
        public event Action<Vector2> Tap;
        /// <summary>Movement as a fraction of the screen width.</summary>
        public event Action<Vector2> Rotate;
        public event Action<float> Pinch;
        public bool Enabled { get; set; }

        [Tooltip("A touch that moves further is a drag. In pixels of a 160 dpi screen")] [SerializeField] float tapMaxMove = 12f;
        [Tooltip("Zoom per notch of the mouse wheel")] [SerializeField] float wheelStep = 0.08f;

        bool tracking, dragging;
        Vector2 start, last;
        float pinchDistance;

        /// <summary>12 px in the design means 12 px at 160 dpi; real phones have 3 times as many.</summary>
        static float DpiScale => Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;

        void Update()
        {
            if (!Enabled) { tracking = false; pinchDistance = 0; return; }

            if (Input.touchCount >= 2)
            {
                tracking = false;
                float d = Vector2.Distance(Input.GetTouch(0).position, Input.GetTouch(1).position);
                if (pinchDistance > 1f) Pinch?.Invoke(d / pinchDistance);
                pinchDistance = d;
                return;
            }
            pinchDistance = 0;

            if (Input.touchCount == 1)
            {
                Touch t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Began) Begin(t.position, EventSystem.current.IsPointerOverGameObject(t.fingerId));
                else if (t.phase == TouchPhase.Ended) End(t.position);
                else if (t.phase == TouchPhase.Canceled) tracking = false;
                else Move(t.position);
                return;
            }

            if (Input.GetMouseButtonDown(0)) Begin(Input.mousePosition, EventSystem.current.IsPointerOverGameObject());
            // Not "else": a quick click can go down and up within one frame.
            if (Input.GetMouseButtonUp(0)) End(Input.mousePosition);
            else if (Input.GetMouseButton(0)) Move(Input.mousePosition);
            if (Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f) Pinch?.Invoke(1f + Input.mouseScrollDelta.y * wheelStep);
        }

        void Begin(Vector2 p, bool overUi)
        {
            tracking = !overUi;
            dragging = false;
            start = last = p;
        }

        void Move(Vector2 p)
        {
            if (!tracking) return;
            if (!dragging && Vector2.Distance(start, p) > tapMaxMove * DpiScale) dragging = true;
            if (dragging) Rotate?.Invoke((p - last) / Screen.width);
            last = p;
        }

        /// <summary>One press without dragging is one tap, however long it was held.</summary>
        void End(Vector2 p)
        {
            Move(p);
            if (tracking && !dragging) Tap?.Invoke(p);
            tracking = false;
        }
    }
}
