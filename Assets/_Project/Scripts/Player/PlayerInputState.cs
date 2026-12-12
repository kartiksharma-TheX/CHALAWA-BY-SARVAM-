using UnityEngine;

namespace Chhalawa.Player
{
    /// <summary>
    /// One input surface for keyboard, mouse and touch. The controller reads this; the touch layer
    /// writes it. Nothing else in the game touches raw input, so a new control scheme is one file.
    /// </summary>
    public static class PlayerInputState
    {
        public static Vector2 Move;          // -1..1, x strafe, y forward
        public static Vector2 LookDelta;     // degrees this frame
        public static bool Sprint;
        public static bool Crouch;
        public static bool InteractPressed;  // consumed by the controller

        public static void Reset()
        {
            Move = Vector2.zero;
            LookDelta = Vector2.zero;
            Sprint = false;
            Crouch = false;
            InteractPressed = false;
        }

        public static bool ConsumeInteract()
        {
            if (!InteractPressed) return false;
            InteractPressed = false;
            return true;
        }
    }
}
