using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Unscrew.Game
{
    /// <summary>
    /// One screw (prefab Prefabs/Screw). Moves are queued: the rules may already have sent it from the buffer to a box while
    /// the first flight is still on screen, so each job waits for the previous one.
    /// </summary>
    public sealed class ScrewView : MonoBehaviour
    {
        [Header("Unscrewing")]
        [SerializeField] float unscrewTime = 0.25f;
        [SerializeField] float turns = 2f;
        [Tooltip("How far it comes out before it flies")] [SerializeField] float liftHeight = 0.34f;

        [Header("Flight")]
        [SerializeField] float flyTime = 0.35f;
        [Tooltip("Height of the arc compared to the distance")] [SerializeField] float arcHeight = 0.12f;

        [Header("Shake: cannot be removed")]
        [SerializeField] float shakeTime = 0.28f;
        [SerializeField] float shakeDistance = 0.035f;
        [SerializeField] int shakeSwings = 3;

        [Header("Hint")]
        [SerializeField] Color glowColor = new Color(1f, 1f, 0.75f);

        public int Index { get; set; }
        public float UnscrewTime => unscrewTime;
        public bool Busy { get; private set; }

        readonly Queue<IEnumerator> jobs = new Queue<IEnumerator>();
        MeshRenderer rend;
        MaterialPropertyBlock block;
        Coroutine shake;
        Vector3 restPosition;

        MeshRenderer Rend => rend != null ? rend : rend = GetComponent<MeshRenderer>();
        public Vector3 HeadPosition => transform.TransformPoint(0, ProcMesh.HeadHeight, 0);

        /// <summary>Hides only the mesh: the job queue runs on this object and must stay active.</summary>
        public bool Visible { set => Rend.enabled = value; }

        public void Enqueue(IEnumerator job)
        {
            jobs.Enqueue(job);
            if (!Busy) StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            Busy = true;
            while (jobs.Count > 0) yield return jobs.Dequeue();
            Busy = false;
        }

        public IEnumerator Unscrew()
        {
            if (shake != null) { StopCoroutine(shake); shake = null; transform.localPosition = restPosition; }
            SetGlow(0);
            Rend.shadowCastingMode = ShadowCastingMode.Off;
            Vector3 from = transform.localPosition, up = transform.localRotation * Vector3.up;
            Quaternion rot = transform.localRotation;
            for (float t = 0; t < 1; t += Time.deltaTime / unscrewTime)
            {
                transform.localPosition = from + up * (liftHeight * t * t);
                transform.localRotation = rot * Quaternion.Euler(0, -360f * turns * t, 0);
                yield return null;
            }
            transform.localPosition = from + up * liftHeight;
            transform.localRotation = rot;
            transform.SetParent(null, true);
        }

        /// <summary>Arc to a holder in front of the camera. "ready" delays the start (the box may still be sliding in). "speed" above 1 is faster.</summary>
        public IEnumerator FlyTo(Func<Transform> target, Func<bool> ready, Func<float> size, float speed, Action arrived)
        {
            while (!ready()) yield return null;
            Visible = true;
            Transform holder = target();
            float scale = size(), time = flyTime / speed;
            transform.SetParent(null, true);
            Vector3 a = transform.position, sa = transform.localScale;
            Quaternion ra = transform.rotation;
            for (float t = 0; t < 1; t += Time.deltaTime / time)
            {
                float k = t * t * (3 - 2 * t);
                if (holder == null) yield break; // the level was closed while this screw was in the air
                Vector3 b = holder.position;
                Vector3 mid = Vector3.Lerp(a, b, 0.5f) + Vector3.up * (Vector3.Distance(a, b) * arcHeight);
                transform.position = Vector3.Lerp(Vector3.Lerp(a, mid, k), Vector3.Lerp(mid, b, k), k);
                transform.rotation = Quaternion.Slerp(ra, holder.rotation, k);
                transform.localScale = Vector3.Lerp(sa, Vector3.one * scale, k);
                yield return null;
            }
            if (holder == null) yield break;
            transform.SetPositionAndRotation(holder.position, holder.rotation);
            transform.localScale = Vector3.one * scale;
            transform.SetParent(holder, true);
            arrived?.Invoke();
        }

        public void ShakeBlocked()
        {
            if (Busy || shake != null) return;
            restPosition = transform.localPosition;
            shake = StartCoroutine(Shake());
        }

        IEnumerator Shake()
        {
            Vector3 side = transform.localRotation * Vector3.right;
            for (float t = 0; t < 1; t += Time.deltaTime / shakeTime)
            {
                transform.localPosition = restPosition + side * (Mathf.Sin(t * Mathf.PI * 2 * shakeSwings) * shakeDistance * (1 - t));
                yield return null;
            }
            transform.localPosition = restPosition;
            shake = null;
        }

        public void SetGlow(float amount)
        {
            if (amount <= 0) { Rend.SetPropertyBlock(null); return; }
            block ??= new MaterialPropertyBlock();
            block.SetColor(ToyMaterials.FlashColor, glowColor);
            block.SetFloat(ToyMaterials.Flash, amount);
            Rend.SetPropertyBlock(block);
        }
    }
}
