using UnityEngine;

namespace Apex.Core
{
    /// <summary>
    /// Pure math helpers shared by physics, AI and UI. Kept free of engine state
    /// so the EditMode tests can exercise them deterministically.
    /// </summary>
    public static class ApexMath
    {
        /// <summary>
        /// Speed-sensitive steering: full lock at low speed, tightening to a small
        /// fraction at top speed. t is normalised speed 0..1.
        /// </summary>
        public static float SteeringFactor(float t)
        {
            t = Mathf.Clamp01(t);
            // Smooth cubic falloff: 1.0 -> ~0.22 at 1.0
            return Mathf.Lerp(1f, 0.22f, t * t * (3f - 2f * t));
        }

        /// <summary>
        /// Longitudinal weight transfer in metres of suspension compression equivalent.
        /// Positive under braking (nose dive), negative under acceleration (squat).
        /// </summary>
        public static float LongitudinalTransfer(float accelMps2, float wheelBase, float cgHeight)
        {
            if (wheelBase <= 0f) return 0f;
            return (accelMps2 * cgHeight) / 9.81f / wheelBase;
        }

        /// <summary>
        /// Lateral weight transfer, used for body roll and tyre load sensitivity.
        /// </summary>
        public static float LateralTransfer(float lateralAccelMps2, float trackWidth, float cgHeight)
        {
            if (trackWidth <= 0f) return 0f;
            return (lateralAccelMps2 * cgHeight) / 9.81f / trackWidth;
        }

        /// <summary>
        /// Traction-circle clamp: scale the requested force vector to stay within the grip budget.
        /// </summary>
        public static Vector2 TractionCircle(Vector2 requested, float gripBudget)
        {
            float mag = requested.magnitude;
            if (mag <= gripBudget || mag <= 1e-5f) return requested;
            return requested / mag * gripBudget;
        }

        /// <summary>Nitro charge recharge per second, clamped 0..100.</summary>
        public static float ClampNitro(float value) => Mathf.Clamp(value, 0f, 100f);

        /// <summary>Exponential approach used by RPM simulation.</summary>
        public static float ExpApproach(float current, float target, float rate, float dt)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-rate * dt));
        }

        /// <summary>Slip angle in degrees between forward and velocity direction.</summary>
        public static float SlipAngleDegrees(Vector3 forward, Vector3 velocity)
        {
            Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
            if (flat.sqrMagnitude < 0.25f) return 0f;
            forward.y = 0f;
            float angle = Vector3.SignedAngle(forward.normalized, flat.normalized, Vector3.up);
            return Mathf.Abs(angle);
        }

        /// <summary>Perfect-nitro window: returns true if activation happened inside the bonus window.</summary>
        public static bool InPerfectWindow(float secondsSinceDriftExit, float window) =>
            secondsSinceDriftExit >= 0f && secondsSinceDriftExit <= window;

        /// <summary>Level curve: XP required to reach the next level from the given level.</summary>
        public static int XpForLevel(int level) => Mathf.RoundToInt(950f * Mathf.Pow(Mathf.Max(1, level), 1.55f));
    }
}
