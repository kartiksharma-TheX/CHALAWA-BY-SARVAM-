namespace Apex.Vehicles
{
    public enum VehicleClass
    {
        StreetSport,
        TunedPerformance,
        Supercar,
        Hypercar,
        TrackWeapon,
        ExtremeConcept,
        ElectricPerformance,
        ClassicPerformance
    }

    public enum UpgradeCategory { Engine, Turbo, Transmission, Tyres, Suspension, Brakes, Nitro }

    /// <summary>
    /// Tunable performance envelope for a vehicle. Values are designer-facing,
    /// roughly analogous to real numbers but normalised for arcade balance.
    /// </summary>
    [System.Serializable]
    public struct VehicleStats
    {
        public float topSpeedKmh;      // 160 .. 340
        public float acceleration;     // 0..1 arcade scale
        public float handling;         // 0..1
        public float braking;          // 0..1
        public float grip;             // 0..1 lateral grip budget
        public float driftFactor;      // 0..1 how willingly it slides
        public float nitroPower;       // 0..1 boost strength
        public float weightKg;         // used for mass + transfer
        public float powerToWeight;    // derived display stat

        public static VehicleStats Lerp(VehicleStats a, VehicleStats b, float t)
        {
            return new VehicleStats
            {
                topSpeedKmh = UnityEngine.Mathf.Lerp(a.topSpeedKmh, b.topSpeedKmh, t),
                acceleration = UnityEngine.Mathf.Lerp(a.acceleration, b.acceleration, t),
                handling = UnityEngine.Mathf.Lerp(a.handling, b.handling, t),
                braking = UnityEngine.Mathf.Lerp(a.braking, b.braking, t),
                grip = UnityEngine.Mathf.Lerp(a.grip, b.grip, t),
                driftFactor = UnityEngine.Mathf.Lerp(a.driftFactor, b.driftFactor, t),
                nitroPower = UnityEngine.Mathf.Lerp(a.nitroPower, b.nitroPower, t),
                weightKg = UnityEngine.Mathf.Lerp(a.weightKg, b.weightKg, t),
                powerToWeight = UnityEngine.Mathf.Lerp(a.powerToWeight, b.powerToWeight, t),
            };
        }
    }
}
