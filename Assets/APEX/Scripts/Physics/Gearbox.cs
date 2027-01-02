using UnityEngine;

namespace Apex.Physics
{
    /// <summary>
    /// Six-speed gearbox with RPM simulation. Pure logic — EditMode tests cover it.
    /// </summary>
    public sealed class Gearbox
    {
        public const int GearCount = 6;
        public const float MinRpm = 900f;
        public const float MaxRpm = 7800f;
        public const float ShiftUpRpm = 7100f;
        public const float ShiftDownRpm = 2600f;

        public int CurrentGear { get; private set; } = 1;
        public float Rpm { get; private set; } = MinRpm;

        /// <summary>Fraction of the speed range each gear covers (geometric spread).</summary>
        private static float GearRatio(int gear) => Mathf.Pow(0.62f, GearCount - gear); // gear1 .. gear6

        /// <summary>
        /// Advance the gearbox simulation. Returns true on the frame a shift occurred.
        /// </summary>
        public bool Update(float speedKmh, float maxSpeedKmh, float throttle, float dt)
        {
            maxSpeedKmh = Mathf.Max(40f, maxSpeedKmh);
            float topOfGear = maxSpeedKmh * GearRatio(CurrentGear);
            float prevRatioTop = CurrentGear > 1 ? maxSpeedKmh * GearRatio(CurrentGear - 1) : 0f;
            float frac = Mathf.Clamp01((speedKmh - prevRatioTop * 0.45f) / Mathf.Max(1f, topOfGear - prevRatioTop * 0.45f));
            float targetRpm = MinRpm + frac * (MaxRpm - MinRpm);
            Rpm = Core.ApexMath.ExpApproach(Rpm, targetRpm, 6f, dt);

            bool shifted = false;
            if (Rpm > ShiftUpRpm && CurrentGear < GearCount && throttle > 0.1f)
            {
                CurrentGear++;
                Rpm *= 0.72f;
                shifted = true;
            }
            else if (Rpm < ShiftDownRpm && CurrentGear > 1 && throttle < 0.35f)
            {
                CurrentGear--;
                Rpm = Mathf.Min(Rpm / 0.72f, MaxRpm);
                shifted = true;
            }
            return shifted;
        }

        public void Reset()
        {
            CurrentGear = 1;
            Rpm = MinRpm;
        }
    }
}
