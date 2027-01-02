using UnityEngine;
using Apex.Core;

namespace Apex.Physics
{
    /// <summary>
    /// Nitro energy model: 100 units, recharges over time + big bonus on drift exit.
    /// Activating within the post-drift perfect window yields "Perfect Nitro" (x1.5 power
    /// + shockwave burst). Drift end grants bonus charge. All tuning is per-vehicle via stats.
    /// </summary>
    public sealed class NitroSystem : MonoBehaviour
    {
        [SerializeField] private float charge = 60f;
        [SerializeField] private float rechargePerSecond = 6.5f;
        [SerializeField] private float drainPerSecond = 26f;
        [SerializeField] private float driftExitBonus = 22f;
        private const float PerfectWindowSeconds = 0.9f;
        private const float CostPerSecond = 100f; // unused constant kept for clarity of model

        private bool _active;
        private bool _perfect;
        private float _driftExitTime = -999f;
        private string _vehicleId = "vehicle";

        public float Charge => charge;
        public float Normalized => charge / 100f;
        public bool IsActive => _active;
        public bool IsPerfect => _perfect;
        public float PerfectWindowRemaining => Mathf.Max(0f, PerfectWindowSeconds - (Time.time - _driftExitTime));

        public void Configure(string vehicleId) => _vehicleId = vehicleId;

        public void NotifyDriftExit()
        {
            _driftExitTime = Time.time;
            charge = Mathf.Clamp(charge + driftExitBonus, 0f, 100f);
        }

        /// <summary>Returns current nitro power multiplier (1 = none).</summary>
        public float Tick(IApexVehicleInput input, float dt)
        {
            bool wantsNitro = input != null && input.Nitro;
            if (wantsNitro && charge > 1f && !_active)
            {
                _active = true;
                _perfect = ApexMath.InPerfectWindow(Time.time - _driftExitTime, PerfectWindowSeconds);
                EventBus.Publish(new NitroActivated { VehicleId = _vehicleId, Perfect = _perfect });
            }
            else if (_active && (!wantsNitro || charge <= 0f))
            {
                _active = false;
                _perfect = false;
                EventBus.Publish(new NitroDeactivated { VehicleId = _vehicleId });
            }

            if (_active)
            {
                charge -= drainPerSecond * dt;
                if (charge <= 0f)
                {
                    charge = 0f;
                    _active = false;
                    _perfect = false;
                    EventBus.Publish(new NitroDeactivated { VehicleId = _vehicleId });
                }
            }
            else
            {
                charge += rechargePerSecond * dt;
                charge = Mathf.Clamp(charge, 0f, 100f);
            }
            return _active ? (_perfect ? 1.5f : 1f) : 0f;
        }
    }
}
