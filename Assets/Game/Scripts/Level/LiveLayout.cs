using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>
    /// Base for scripts that place other objects. Runs every frame in the game, and also while editing:
    /// Unity itself calls LateUpdate only now and then in edit mode, so results would show up late.
    /// </summary>
    [ExecuteAlways]
    public abstract class LiveLayout : MonoBehaviour
    {
        protected abstract void Layout();

        protected virtual void OnEnable()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.EditorApplication.update += EditTick;
#endif
            Layout();
        }

        protected virtual void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.update -= EditTick;
#endif
        }

        protected virtual void LateUpdate() => Layout();

#if UNITY_EDITOR
        void EditTick()
        {
            if (this == null || Application.isPlaying) { UnityEditor.EditorApplication.update -= EditTick; return; }
            int before = Placement();
            Layout();
            if (Placement() != before) UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        int Placement()
        {
            int hash = transform.localToWorldMatrix.GetHashCode();
            foreach (Transform t in transform) hash = hash * 31 + t.localToWorldMatrix.GetHashCode() + (t.gameObject.activeSelf ? 1 : 0);
            return hash;
        }
#endif
    }
}
