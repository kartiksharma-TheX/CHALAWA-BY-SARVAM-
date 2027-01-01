using UnityEngine;

namespace Apex.Physics
{
    public interface IApexVehicleInput
    {
        float Steer { get; }     // -1..1 (right positive)
        float Throttle { get; }  // 0..1
        float Brake { get; }     // 0..1
        bool Handbrake { get; }
        bool Nitro { get; }
    }

    /// <summary>Keyboard/editor fallback used when no touch device is present.</summary>
    public sealed class KeyboardVehicleInput : IApexVehicleInput
    {
        public float Steer => (Key(KeyCode.D) || Key(KeyCode.RightArrow) ? 1f : 0f)
                            - (Key(KeyCode.A) || Key(KeyCode.LeftArrow) ? 1f : 0f);
        public float Throttle => Key(KeyCode.W) || Key(KeyCode.UpArrow) ? 1f : 0f;
        public float Brake => Key(KeyCode.S) || Key(KeyCode.DownArrow) ? 1f : 0f;
        public bool Handbrake => Key(KeyCode.Space);
        public bool Nitro => Key(KeyCode.LeftShift) || Key(KeyCode.RightShift);

        private static bool Key(KeyCode k) => UnityEngine.Input.GetKey(k);
    }
}
