using System;
using System.Collections;
using System.Collections.Generic;
using Unscrew.Core;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>
    /// Shows the running level. It replays the events of LevelState and never changes the rules state by itself.
    /// The camera stands still; the model turns and scales in front of it, in the middle of the "Model Area" of the HUD.
    /// </summary>
    public sealed class LevelView : MonoBehaviour
    {
        /// <summary>The camera distance in the level files fits this part of a 1080 x 2340 screen.</summary>
        public const float ReferenceAspect = 1080f / 2340f, ReferenceAreaHeight = 0.53f;

        [Header("Objects")]
        [SerializeField] Camera cam;
        [Tooltip("UI rectangle the model has to fit into. Resize it to make every model bigger or smaller")] [SerializeField] RectTransform area;
        [SerializeField] BoxBarView boxes;
        [SerializeField] BufferView buffer;

        [Header("Turning and zoom")]
        [Tooltip("Degrees for a drag across the whole screen")] [SerializeField] float turnSpeed = 300f;
        [Tooltip("Higher stops the spin sooner after the finger lifts")] [SerializeField] float spinBrake = 7f;
        [Tooltip("Higher follows zoom and the aim button more tightly")] [SerializeField] float followSpeed = 12f;

        [Header("Touch")]
        [Tooltip("Touch area of a screw compared to its drawn size")] [SerializeField] float touchScale = 1.5f;
        [Tooltip("Smallest touch area, as a part of the screen width. Keeps small, far screws easy to hit with a finger")] [Range(0, 0.3f)] [SerializeField] float minTouchSize = 0.12f;

        [Header("Hint glow")]
        [Range(0, 1)] [SerializeField] float hintStrength = 0.7f;
        [SerializeField] float hintSpeed = 5f;

        public LevelState State { get; private set; }
        public ModelInstance Model { get; private set; }
        public Camera Camera => cam;

        /// <summary>Raised when a screw physically lands in the basket or side tray.</summary>
        public event Action PocketChanged;

        Transform pivot;
        Vector3 center, centerTarget;
        float zoom = 1, zoomTarget = 1, zoomMin, zoomMax;
        Quaternion homeRotation;
        bool returningHome;
        Vector2 spin;
        int hinted = -1, fallingParts;
        readonly RaycastHit[] hits = new RaycastHit[32];

        public float Zoom01 => Mathf.InverseLerp(zoomMin, zoomMax, zoomTarget);
        public bool Busy
        {
            get
            {
                if (boxes.Busy || fallingParts > 0) return true;
                foreach (ScrewView s in Model.Screws) if (s.Busy) return true;
                return false;
            }
        }

        /// <summary>Builds the model and the rules state. Play the events of State.Start afterwards to bring in the first boxes.</summary>
        public void Build(LevelData data)
        {
            Clear();
            // Built at the origin without rotation, so blocking rays see exact model coordinates.
            pivot = new GameObject("Model " + data.id).transform;
            Model = ModelBuilder.Build(data, pivot);
            State = new LevelState(new LevelDef(data, BlockingService.Compute(data, Model)));
            pivot.SetParent(transform, true);

            center = centerTarget = Model.LocalBounds().center * data.model.scale;
            zoomMin = data.camera.zoom[0];
            zoomMax = data.camera.zoom[1];
            homeRotation = Home(data);
            pivot.rotation = cam.transform.rotation * homeRotation;
            PlacePivot();
            boxes.gameObject.SetActive(true);
            buffer.gameObject.SetActive(true);
            boxes.Build(State.Def.BoxSlots, State.Def.BoxCapacity);
            buffer.Build(State.Def.BufferSlots, State.Def.BufferMax);
        }

        /// <summary>Removes the level and hides the shelf and the tray until the next one.</summary>
        public void Clear()
        {
            StopAllCoroutines();
            PocketChanged = null;
            hinted = -1;
            fallingParts = 0;
            warningOn = returningHome = false;
            zoom = zoomTarget = 1;
            spin = Vector2.zero;
            if (Model != null)
            {
                // Pieces in flight are not children of the pivot any more. Inactive at once, destroyed at the end of the frame.
                foreach (PartView p in Model.Parts) Remove(p);
                foreach (ScrewView s in Model.Screws) Remove(s);
                Remove(pivot);
            }
            Model = null;
            State = null;
            boxes.Clear();
            buffer.Clear();
            boxes.gameObject.SetActive(false);
            buffer.gameObject.SetActive(false);
        }

        static void Remove(Component c)
        {
            if (c == null) return;
            c.gameObject.SetActive(false);
            Destroy(c.gameObject);
        }

        static Quaternion Home(LevelData data) => Quaternion.Euler(-data.camera.pitch, 0, 0) * Quaternion.Euler(0, data.camera.yaw, 0);

        /// <summary>Puts the model in the middle of the area, far enough away to fit.</summary>
        void PlacePivot()
        {
            float wanted = State.Def.Data.camera.distance;
            if (Frame(wanted, out Vector3 at)) pivot.position = at;
            pivot.localScale = Vector3.one * zoom;
            Model.Root.localPosition = -center;
        }

        bool Frame(float distance, out Vector3 position)
        {
            position = default;
            if (!ScreenArea.Viewport(area, out Rect view)) return false;
            float fit = Mathf.Max(ReferenceAspect / (cam.aspect * view.width), ReferenceAreaHeight / view.height);
            position = ScreenArea.CenterAt(cam, view, distance * fit);
            return true;
        }

#if UNITY_EDITOR
        /// <summary>Edit mode only: shows a level exactly where the game will put it. Returns the object to destroy later.</summary>
        public GameObject BuildPreview(LevelData data)
        {
            var root = new GameObject("Preview " + data.id);
            ModelInstance model = ModelBuilder.Build(data, root.transform);
            model.Root.localPosition = -model.LocalBounds().center * data.model.scale;
            root.transform.rotation = cam.transform.rotation * Home(data);
            if (Frame(data.camera.distance, out Vector3 at)) root.transform.position = at;
            return root;
        }
#endif

        // ------------------------------------------------------------ camera feel

        public void RotateBy(Vector2 screenFraction)
        {
            returningHome = false;
            spin = screenFraction * turnSpeed;
            Turn(spin);
        }

        void Turn(Vector2 degrees) =>
            pivot.rotation = Quaternion.AngleAxis(-degrees.x, cam.transform.up) * Quaternion.AngleAxis(degrees.y, cam.transform.right) * pivot.rotation;

        public void ZoomBy(float factor) => zoomTarget = Mathf.Clamp(zoomTarget * factor, zoomMin, zoomMax);
        public void SetZoom01(float v) => zoomTarget = Mathf.Lerp(zoomMin, zoomMax, v);

        /// <summary>Aim button: center on what is left of the model and turn back to the start view.</summary>
        public void Recenter()
        {
            centerTarget = Model.LocalBounds(i => !State.IsFallen(i)).center * Model.Root.localScale.x;
            zoomTarget = 1;
            returningHome = true;
        }

        bool draggedThisFrame;
        public void MarkDragging() => draggedThisFrame = true;

        void LateUpdate()
        {
            if (Model == null) return;
            float k = 1 - Mathf.Exp(-followSpeed * Time.deltaTime);
            zoom = Mathf.Lerp(zoom, zoomTarget, k);
            center = Vector3.Lerp(center, centerTarget, k * 0.6f);
            if (returningHome)
            {
                Quaternion home = cam.transform.rotation * homeRotation;
                pivot.rotation = Quaternion.Slerp(pivot.rotation, home, k);
                if (Quaternion.Angle(pivot.rotation, home) < 0.2f) returningHome = false;
            }
            else if (!draggedThisFrame && spin.sqrMagnitude > 0.0001f)
            {
                spin *= Mathf.Exp(-spinBrake * Time.deltaTime);
                Turn(spin);
            }
            draggedThisFrame = false;
            PlacePivot();
            if (hinted >= 0) Model.Screws[hinted].SetGlow(hintStrength * (0.5f + 0.5f * Mathf.Sin(Time.time * hintSpeed)));
        }

        // ------------------------------------------------------------ picking

        /// <summary>
        /// Screw under a tap, or -1. A tap on a drawn head always picks that head. A tap beside it picks the nearest head
        /// within the touch area. Heads hidden by solid parts are ignored; heads behind glass can be tapped.
        /// </summary>
        public int PickScrew(Vector2 screen)
        {
            int direct = -1, near = -1;
            float directDistance = float.MaxValue, nearGap = float.MaxValue;
            float pixelsPerUnit = Screen.height / (2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            float finger = minTouchSize * 0.5f * Mathf.Min(Screen.width, Screen.height * 0.6f);
            Ray ray = cam.ScreenPointToRay(screen);
            for (int s = 0; s < Model.Screws.Length; s++)
            {
                if (State.PlaceOf(s) != ScrewPlace.Model) continue;
                Transform t = Model.Screws[s].transform;
                Vector3 head = Model.Screws[s].HeadPosition;
                if (Vector3.Dot(t.up, cam.transform.position - head) < 0) continue;
                float size = ProcMesh.HeadRadius * t.lossyScale.x;

                if (new Plane(t.up, head).Raycast(ray, out float distance) && distance < directDistance)
                {
                    Vector3 point = ray.GetPoint(distance);
                    if (Vector3.Distance(point, head) <= size && IsVisible(point)) { direct = s; directDistance = distance; }
                }
                if (direct >= 0) continue;

                Vector3 p = cam.WorldToScreenPoint(head);
                float drawn = size * pixelsPerUnit / p.z, gap = Vector2.Distance(screen, p) - drawn;
                if (gap > Mathf.Max(drawn * touchScale, finger) - drawn || gap >= nearGap || !IsPartlyVisible(t, head)) continue;
                near = s;
                nearGap = gap;
            }
            return direct >= 0 ? direct : near;
        }

        bool IsPartlyVisible(Transform screw, Vector3 head)
        {
            if (IsVisible(head)) return true;
            const float rim = ProcMesh.HeadRadius * 0.7f, top = ProcMesh.HeadHeight;
            return IsVisible(screw.TransformPoint(rim, top, 0)) || IsVisible(screw.TransformPoint(-rim, top, 0)) ||
                   IsVisible(screw.TransformPoint(0, top, rim)) || IsVisible(screw.TransformPoint(0, top, -rim));
        }

        public bool IsVisible(Vector3 head)
        {
            Vector3 eye = cam.transform.position, to = head - eye;
            int n = Physics.RaycastNonAlloc(eye, to.normalized, hits, to.magnitude - 0.015f);
            for (int i = 0; i < n; i++)
                if (!hits[i].collider.TryGetComponent(out PartView part) || !part.IsGlass) return false;
            return true;
        }

        /// <summary>Point on the model under the finger, in model space (for the hammer).</summary>
        public bool PickPoint(Vector2 screen, out Vector3 local)
        {
            if (Physics.Raycast(cam.ScreenPointToRay(screen), out RaycastHit hit))
            {
                local = Model.Root.InverseTransformPoint(hit.point);
                return true;
            }
            int s = PickScrew(screen);
            local = s >= 0 ? Model.Screws[s].transform.localPosition : default;
            return s >= 0;
        }

        /// <summary>Direction from the model toward the camera, in model space.</summary>
        public Vector3 TowardCamera => Model.Root.InverseTransformDirection(-cam.transform.forward).normalized;

        // ------------------------------------------------------------ hint

        /// <summary>Glow on a good free screw. Prefers one that fits an open box and can be seen right now.</summary>
        public int ShowHint()
        {
            HideHint();
            int best = -1, bestScore = -1;
            for (int s = 0; s < Model.Screws.Length; s++)
            {
                if (!State.IsLegalMove(s)) continue;
                ScrewView v = Model.Screws[s];
                int score = State.FindOpenSlot(State.Def.ScrewColor[s]) >= 0 ? 2 : 0;
                if (Vector3.Dot(v.transform.up, cam.transform.position - v.HeadPosition) > 0 && IsVisible(v.HeadPosition)) score++;
                if (score > bestScore) { best = s; bestScore = score; }
            }
            return hinted = best;
        }

        public void HideHint()
        {
            if (hinted >= 0) Model.Screws[hinted].SetGlow(0);
            hinted = -1;
        }

        // ------------------------------------------------------------ replay

        public void Play(List<GameEvent> events)
        {
            string[] colors = State.Def.Data.colors;
            ScrewView lastMoved = Model.Screws[0];
            foreach (GameEvent e in events)
            {
                if (e.Type == GameEventType.ScrewRemoved) lastMoved = Model.Screws[e.Screw];
                switch (e.Type)
                {
                    case GameEventType.ScrewBlocked:
                        Model.Screws[e.Screw].ShakeBlocked();
                        foreach (int p in State.ActiveBlockers(e.Screw)) Model.Parts[p].Flash();
                        FeedbackService.Blocked();
                        break;
                    case GameEventType.ScrewNoRoom:
                        Model.Screws[e.Screw].ShakeBlocked();
                        FeedbackService.Blocked();
                        break;
                    case GameEventType.ScrewRemoved:
                        if (e.Screw == hinted) HideHint();
                        Model.Screws[e.Screw].Enqueue(Model.Screws[e.Screw].Unscrew());
                        FeedbackService.Unscrew();
                        break;
                    case GameEventType.ScrewToBox: ToBox(e, 1f, false); break;
                    case GameEventType.BufferMovedToBox: ToBox(e, 1.25f, true); break;
                    case GameEventType.BasketMovedToBox:
                    case GameEventType.SideTrayMovedToBox:
                        ToBox(e, 1.25f, true);
                        PocketChanged?.Invoke();
                        break;
                    case GameEventType.ScrewToBuffer:
                        Transform hole = buffer.Hole(e.Index);
                        Fly(e.Screw, () => hole, () => true, () => buffer.ScrewScale, 1f, () => FeedbackService.ScrewLanded(false));
                        break;
                    case GameEventType.ScrewToBasket: ToPocket(e.Screw, buffer.Basket); break;
                    case GameEventType.BufferMovedToSideTray: ToPocket(e.Screw, buffer.SideTray); break;
                    case GameEventType.PlateFell: StartCoroutine(DropPart(Model.Parts[e.Part], lastMoved)); break;
                    case GameEventType.BoxOpened: boxes.Open(e.Slot, e.Box, GameConfig.Current.ScrewColor(colors[e.Color])); break;
                    case GameEventType.BoxFilled: boxes.Fill(e.Box); break;
                    case GameEventType.BufferExpanded: buffer.Expand(e.Index); break;
                }
            }
            UpdateWarning();
        }

        void UpdateWarning()
        {
            bool wasOn = warningOn;
            warningOn = State.BufferCapacity - State.BufferUsed == 1 && State.Status == GameStatus.Playing;
            for (int i = 0; i < State.BufferCapacity; i++) if (State.BufferAt(i) < 0) { buffer.WarningHole = i; break; }
            buffer.SetWarning(warningOn);
            if (warningOn && !wasOn) FeedbackService.BufferWarning();
        }
        bool warningOn;

        void Fly(int screw, Func<Transform> to, Func<bool> ready, Func<float> size, float speed, Action arrived) =>
            Model.Screws[screw].Enqueue(Model.Screws[screw].FlyTo(to, ready, size, speed, arrived));

        void ToBox(GameEvent e, float speed, bool quiet)
        {
            BoxView box = boxes.Get(e.Box);
            Fly(e.Screw, () => box.Hole(e.Index), () => box.Ready, () => box.ScrewScale, speed, () =>
            {
                box.Arrived++;
                FeedbackService.ScrewLanded(quiet);
            });
        }

        void ToPocket(int screw, Transform pocket)
        {
            Fly(screw, () => pocket, () => true, () => buffer.ScrewScale * 0.5f, 1f, () =>
            {
                Model.Screws[screw].Visible = false;
                PocketChanged?.Invoke();
            });
        }

        IEnumerator DropPart(PartView part, ScrewView lastScrew)
        {
            fallingParts++;
            yield return new WaitForSeconds(lastScrew.UnscrewTime * 0.9f);
            FeedbackService.PartFell(part.Material);
            part.StartCoroutine(part.Fall(pivot.position, cam.transform.rotation));
            yield return new WaitForSeconds(part.FallTime * 0.5f);
            fallingParts--;
        }
    }
}
