using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>Puts a grey-box mesh on a prefab (used by the anchors), so no mesh asset has to be saved.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ProcShape : MonoBehaviour
    {
        [Tooltip("proc/box, proc/cylinder, proc/ring, proc/sphere, proc/prism, or a mesh path under Resources/Meshes")]
        public string mesh = "proc/box";
        public Vector3 size = Vector3.one;
        [PartColor] public string color = "brown";

        void OnEnable() { Apply(); }
#if UNITY_EDITOR
        // Unity does not allow mesh changes inside OnValidate itself.
        void OnValidate() { UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) Apply(); }; }
#endif

        public void Apply()
        {
            Mesh m = ProcMesh.Get(mesh, size);
            GetComponent<MeshFilter>().sharedMesh = m;
            GetComponent<MeshRenderer>().sharedMaterial = ToyMaterials.Part(color, false);
            if (TryGetComponent(out MeshCollider c)) c.sharedMesh = m;
        }
    }
}
