using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>One part. The object name is its id; position and rotation come from the transform.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class PartAuthoring : MonoBehaviour
    {
        [Tooltip("proc/box, proc/cylinder, proc/ring, proc/sphere, proc/prism, or a mesh path under Resources/Meshes")]
        public string mesh = "proc/box";
        [Tooltip("Full size. Only used by proc/ meshes")]
        public Vector3 size = Vector3.one;
        public PartMaterial material;
        [PartColor] public string color = "oak";
        [Tooltip("Only a note for the author: how deep the part lies")] public int layer;
        [Tooltip("Start speed when it falls. 0 = use the values of Prefabs/Part")] public Vector3 fallImpulse;

        void OnEnable() { Apply(); }
#if UNITY_EDITOR
        // Unity does not allow mesh changes inside OnValidate itself.
        void OnValidate() { UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) Apply(); }; }
#endif

        void OnDrawGizmosSelected()
        {
            var level = GetComponentInParent<LevelAuthoring>();
            if (level != null) level.lastPart = this;
        }

        public void Apply()
        {
            GetComponent<MeshFilter>().sharedMesh = ProcMesh.Get(mesh, size);
            GetComponent<MeshRenderer>().sharedMaterial = ToyMaterials.Part(color, material == PartMaterial.glass);
        }
    }

    // Lower case on purpose: the names are written to the JSON as they are.
    public enum PartMaterial { wood, metal, plastic, glass }
    public enum ScrewHead { cross, x }
    public enum ScrewType { normal, @lock, hidden }
}
