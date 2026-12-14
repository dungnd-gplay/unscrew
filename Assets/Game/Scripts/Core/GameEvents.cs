namespace Unscrew.Core
{
    public enum GameEventType
    {
        ScrewBlocked,          // Screw; Part = first blocking part, -1 when locked or held by the anchor
        ScrewNoRoom,           // Screw is free, but there is no matching box and the buffer is full
        ScrewRemoved,          // Screw
        ScrewToBox,            // Screw, Slot, Box, Index = hole
        ScrewToBuffer,         // Screw, Index = buffer hole
        ScrewToBasket,         // Screw
        PlateFell,             // Part
        BoxFilled,             // Slot, Box, Color
        BoxOpened,             // Slot, Box, Color
        BufferMovedToBox,      // Screw, Slot, Box, Index = hole
        BasketMovedToBox,      // same
        SideTrayMovedToBox,    // same
        BufferMovedToSideTray, // Screw
        SlotUnlocked,          // Slot
        BufferExpanded,        // Index = new capacity
        LevelStuck,
        LevelResumed,
        LevelWon,
        LevelLost
    }

    /// <summary>One fact that happened in the rules. Views replay these; they never change the state.</summary>
    public readonly struct GameEvent
    {
        public readonly GameEventType Type;
        public readonly int Screw, Part, Slot, Box, Index, Color;

        public GameEvent(GameEventType type, int screw = -1, int part = -1, int slot = -1, int box = -1, int index = -1, int color = -1)
        {
            Type = type; Screw = screw; Part = part; Slot = slot; Box = box; Index = index; Color = color;
        }

        public override string ToString() => $"{Type} screw={Screw} part={Part} slot={Slot} box={Box} index={Index} color={Color}";
    }
}
