using UnityEngine;

namespace Unscrew.Game
{
    /// <summary>Shows a text field as a list of the part paints in GameConfig.</summary>
    public sealed class PartColorAttribute : PropertyAttribute { }

    /// <summary>Shows a text field as a list of the screw colors in GameConfig.</summary>
    public sealed class ScrewColorAttribute : PropertyAttribute { }
}
