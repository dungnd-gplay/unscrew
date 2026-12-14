using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>One screw. The object name is its id; local up is the removal direction.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ScrewAuthoring : MonoBehaviour
    {
        [Tooltip("Parts this screw holds together")] public PartAuthoring[] parts;
        [ScrewColor] public string color = "red";
        public ScrewHead head;
        public ScrewType type;
        [Tooltip("Only for type lock: this screw opens after that one")] public ScrewAuthoring lockedBy;

        void OnEnable() { Apply(); }
#if UNITY_EDITOR
        // Unity does not allow mesh changes inside OnValidate itself.
        void OnValidate() { UnityEditor.EditorApplication.delayCall += () => { if (this != null && isActiveAndEnabled) Apply(); }; }
#endif

        public void Apply()
        {
            GetComponent<MeshFilter>().sharedMesh = ProcMesh.Screw(head.ToString(), GameConfig.Current.SymbolOf(color));
            GetComponent<MeshRenderer>().sharedMaterial = ToyMaterials.Screw(color);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(transform.position, transform.up * 1.5f);
        }
    }
}
