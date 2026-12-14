using System.Collections;
using Unscrew.Core;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>One part of the model (prefab Prefabs/Part). Mesh and paint come from the level.</summary>
    public sealed class PartView : MonoBehaviour
    {
        [Header("Flash: this part is in the way")]
        [SerializeField] Color flashColor = new Color(1f, 0.1f, 0.1f);
        [SerializeField] float flashTime = 0.3f;

        [Header("Fall, when the last screw is out")]
        [Tooltip("Seconds until the part is gone")] [SerializeField] float fallTime = 1.2f;
        [Tooltip("Share of the fall in which it shrinks away")] [Range(0.01f, 1f)] [SerializeField] float shrinkShare = 0.3f;
        [Tooltip("Start speed away from the middle of the model")] [SerializeField] float kickAway = 1.6f;
        [Tooltip("Start speed up")] [SerializeField] float kickUp = 1.8f;
        [Tooltip("Start speed toward the player")] [SerializeField] float kickForward = 1.4f;
        [SerializeField] float tumble = 2.2f;
        [Tooltip("1 = normal gravity")] [SerializeField] float gravityScale = 1f;

        public int Index { get; private set; }
        public string Material { get; private set; }
        public bool IsGlass => Material == "glass";
        public float FallTime => fallTime;

        Vector3 impulse;
        MeshRenderer rend;
        MaterialPropertyBlock block;
        Coroutine flash;

        public void Init(int index, PartData data)
        {
            Index = index;
            Material = data.material;
            impulse = ModelBuilder.ToVector(data.fallImpulse, Vector3.zero);
            rend = GetComponent<MeshRenderer>();
        }

        public void Flash()
        {
            if (flash != null) StopCoroutine(flash);
            flash = StartCoroutine(Pulse());
        }

        IEnumerator Pulse()
        {
            block ??= new MaterialPropertyBlock();
            block.SetColor(ToyMaterials.FlashColor, flashColor);
            for (float t = 0; t < 1; t += Time.deltaTime / flashTime)
            {
                block.SetFloat(ToyMaterials.Flash, Mathf.Sin(t * Mathf.PI));
                rend.SetPropertyBlock(block);
                yield return null;
            }
            rend.SetPropertyBlock(null);
            flash = null;
        }

        /// <summary>Lets go of the model, drops, shrinks away and destroys itself.</summary>
        public IEnumerator Fall(Vector3 modelCenter, Quaternion view)
        {
            GetComponent<Collider>().enabled = false;
            Vector3 away = transform.position - modelCenter, toPlayer = view * Vector3.back;
            Quaternion modelRotation = transform.parent.rotation;
            transform.SetParent(null, true);

            var body = gameObject.AddComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.useGravity = false;
            away.y = 0;
            // Toward the player a little, so the piece is seen leaving instead of dropping through the model.
            body.velocity = impulse != Vector3.zero ? modelRotation * impulse : away.normalized * kickAway + Vector3.up * kickUp + toPlayer * kickForward;
            body.angularVelocity = Vector3.Cross(Vector3.up, away.normalized + toPlayer * 0.3f) * tumble;
            body.AddForce(Physics.gravity * gravityScale, ForceMode.Acceleration);

            Vector3 scale = transform.localScale;
            var step = new WaitForFixedUpdate();
            for (float t = 0; t < fallTime; t += Time.fixedDeltaTime)
            {
                transform.localScale = scale * Mathf.Clamp01((fallTime - t) / (fallTime * shrinkShare));
                yield return step;
                body.AddForce(Physics.gravity * gravityScale, ForceMode.Acceleration);
            }
            Destroy(gameObject);
        }
    }
}
