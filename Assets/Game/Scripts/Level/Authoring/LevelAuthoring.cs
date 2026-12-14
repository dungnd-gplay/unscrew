using Unscrew.Core;
using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>Root of a level that is being edited in a scene. Children carry PartAuthoring and ScrewAuthoring.</summary>
    public sealed class LevelAuthoring : MonoBehaviour
    {
        [Tooltip("Everything except parts and screws; those are read from the children on export")]
        public LevelData header = new LevelData();
        /// <summary>The part selected last; a new screw goes on it.</summary>
        [System.NonSerialized] public PartAuthoring lastPart;
    }
}
