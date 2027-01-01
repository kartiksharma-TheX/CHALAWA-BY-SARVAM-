using System;
using UnityEngine;
using Apex.Core;
using Apex.Vehicles;

namespace Apex.Physics
{
    /// <summary>
    /// Arcade-simulation hybrid vehicle controller.
    ///
    /// Model: Rigidbody for collision response + custom planar dynamics layer:
    ///   - engine force from acceleration curve (speed-dependent), drag, rolling resistance,
    ///     engine braking, brake force with ABS-style modulation,
    ///   - speed-dependent steering with stability-assisted yaw rate,
    ///   - lateral grip via velocity decomposition (traction circle), controlled drift
    ///     (handbrake or high slip), counter-steer friendliness via driftFactor,
    ///   - four raycast wheels for contact/suspension + visual wheel placement,
    ///   - surface-dependent friction (asphalt / offroad / wet via race conditions),
    ///   - airborne handling + landing stability assist,
    ///   - damage accumulation from impacts with visual feedback hooks.
    ///
    /// Different vehicle classes feel different because every tuning knob derives from
    /// VehicleStats (weight, grip, driftFactor, handling) rather than per-class branches.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class ApexVehicleController : MonoBehaviour
    {
        [Header("Identity")]
        public string vehicleId = "kestrel-s";
        public string vehicleName = "Kestrel S";

        [Header("Runtime (read-only intent)")]
        [SerializeField] private VehicleStats stats;
        [SerializeField] private float damage; // 0..1

        [Header("Wheels")]
        [SerializeField] private Transform wheelFL, wheelFR, wheelRL, wheelRR;
        [SerializeField] private float suspensionTravel = 0.09f;
        [SerializeField] private float wheelRadius = 0.34f;

        [Header("Body aids")]
        [SerializeField] private Transform bodyTransform;

        private Rigidbody _rb;
        private IApexVehicleInput _input;
        private NitroSystem _nitro;
        private readonly Gearbox _gearbox = new Gearbox();
        private bool _drifting;
        private bool _wasDrifting;
        private bool _wasGrounded = true;
        private float _bodyRoll, _bodyPitch;
        private float _speedFactor; // normalized top speed

        public VehicleStats Stats => stats;
        public Gearbox Gearbox => _gearbox;
        public bool IsDrifting => _drifting;
        public float Damage01 => damage;
        public NitroSystem Nitro => _nitro;
        public float SpeedKmh => _rb != null ? _rb.linearVelocity.magnitude * 3.6f : 0f;
        public bool Grounded { get; private set; } = true;

        public event Action<bool> GroundedChanged;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _nitro = GetComponent<NitroSystem>();
            if (_nitro == null) _nitro = gameObject.AddComponent<NitroSystem>();
            _nitro.Configure(vehicleId);
            if (bodyTransform == null) bodyTransform = transform;
        }

        public void Initialize(ApexVehicleDefinition def, VehicleStats tunedStats, IApexVehicleInput input)
        {
            vehicleId = def.id;
            vehicleName = def.displayName;
            stats = tunedStats;
            _input = input ?? new KeyboardVehicleInput();
            _rb.mass = Mathf.Clamp(stats.weightKg, 900f, 2600f);
            _gearbox.Reset();
            _nitro.Configure(vehicleId);
        }

        public void SetInput(IApexVehicleInput input) => _input = input;

        /// <summary>Assign wheel/body transforms after spawning (used by the gameplay spawner).</summary>
        public void SetWheels(Transform fl, Transform fr, Transform rl, Transform rr, Transform body = null)
        {
            wheelFL = fl; wheelFR = fr; wheelRL = rl; wheelRR = rr;
            if (body != null) bodyTransform = body;
        }


        private void FixedUpdate()
        {
            if (_input == null) _input = new KeyboardVehicleInput();
            float dt = Time.fixedDeltaTime;

            Vector3 vel = _rb.linearVelocity;
            Vector3 forward = transform.forward;
            Vector3 right = transform.right;
            float forwardSpeed = Vector3.Dot(vel, forward);
            float speedKmh = vel.magnitude * 3.6f;
            _speedFactor = Mathf.Clamp01(speedKmh / Mathf.Max(1f, stats.topSpeedKmh));

            // ---- Ground detection / surface ----
            Grounded = RaycastWheels();
            float surfaceGrip = SurfaceGripFactor(Grounded);

            // ---- Longitudinal forces ----
            bool shifted = _gearbox.Update(speedKmh, stats.topSpeedKmh, _input.Throttle, dt);

            float nitroBoost = _nitro.Tick(_input, dt); // 0 when inactive
            float nitroPower = stats.nitroPower * (nitroBoost > 0f ? (0.55f + 0.45f * stats.nitroPower) * nitroBoost : 0f);

            // Acceleration curve: strong low-end, tapers toward top speed (drag-limited).
            float topSpeedMs = stats.topSpeedKmh / 3.6f;
            float speedRatio = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / Mathf.Max(1f, topSpeedMs));
            float engineAccel = (4.5f + 11.5f * stats.acceleration) * (1f - speedRatio * speedRatio);
            float nitroAccel = nitroPower * 9f;
            float engineBrake = 1.6f + stats.weightKg / 1800f;
            float drag = 0.00042f * vel.magnitude * vel.magnitude * 6f;

            float accel = 0f;
            if (Grounded)
            {
                accel += _input.Throttle * (engineAccel + nitroAccel);
                accel -= Mathf.Sign(forwardSpeed) * engineBrake * (1f - _input.Throttle) * 0.4f;
                // Braking with ABS-style modulation: reduce force if wheels would lock (slip angle high under brake).
                float brakeForce = (14f + 16f * stats.braking) * _input.Brake;
                float slip = ApexMath.SlipAngleDegrees(forward, vel);
                if (slip > 18f && _input.Brake > 0.4f) brakeForce *= 0.55f; // ABS kicking in
                accel -= Mathf.Sign(forwardSpeed) * brakeForce;
                // Reverse if nearly stopped and brake held
                if (_input.Brake > 0.6f && Mathf.Abs(forwardSpeed) < 2.5f) accel = -4.5f;
            }
            accel -= Mathf.Sign(forwardSpeed) * drag;

            Vector3 velChange = forward * accel * dt;

            // ---- Steering / yaw ----
            float steerInput = _input.Steer;
            float steerAngle = steerInput * Mathf.Lerp(38f, 9f, _speedFactor) * ApexMath.SteeringFactor(_speedFactor);
            float yawAuthority = (stats.handling * 0.9f + 0.45f) * (Grounded ? 1f : 0.25f);
            bool handbrake = _input.Handbrake && Grounded;
            _drifting = (handbrake || ApexMath.SlipAngleDegrees(forward, vel) > 26f) && speedKmh > 25f;

            float reverseSign = forwardSpeed < -0.5f ? -1f : 1f;
            float yawRate = steerAngle * Mathf.Deg2Rad * 2.1f * yawAuthority * reverseSign
                            * Mathf.Clamp01(vel.magnitude / 8f);
            if (_drifting) yawRate *= 1.35f + stats.driftFactor * 0.4f;
            // Counter-steer assistance: when sliding and driver steers into the slide, add authority.
            float slideSign = Mathf.Sign(Vector3.Dot(vel, right));
            if (Mathf.Abs(slideSign) > 0f && ApexMath.SlipAngleDegrees(forward, vel) > 12f)
            {
                if (Mathf.Sign(steerInput) == -Mathf.Sign(slideSign))
                    yawRate *= 1.15f + stats.driftFactor * 0.25f;
            }
            transform.Rotate(0f, yawRate * Mathf.Rad2Deg * dt, 0f, Space.Self);

            // ---- Lateral grip (velocity decomposition + traction circle) ----
            Vector3 localVel = transform.InverseTransformDirection(vel);
            float gripBudget = (5.5f + 9.5f * stats.grip) * surfaceGrip;
            if (_drifting) gripBudget *= Mathf.Lerp(0.62f, 0.38f, stats.driftFactor);
            float lateralCorrection = Mathf.Clamp(localVel.x, -gripBudget * dt, gripBudget * dt);
            localVel.x -= lateralCorrection;
            // Longitudinal resistance to sliding in a drift (keeps speed).
            Vector3 newVel = transform.TransformDirection(localVel) + velChange;
            _rb.linearVelocity = new Vector3(newVel.x, vel.y + (Grounded ? 0f : 0f), newVel.z);

            // ---- Suspension visual + body roll/pitch ----
            UpdateBodyAids(accel, dt);

            // ---- Landing stability ----
            if (Grounded && !_wasGrounded)
            {
                // Match pitch/roll to ground normal gently; kill wild post-air rotation.
                Vector3 e = transform.eulerAngles;
                e.x = Mathf.LerpAngle(e.x, 0f, 0.65f);
                e.z = Mathf.LerpAngle(e.z, 0f, 0.65f);
                transform.eulerAngles = e;
                _rb.angularVelocity *= 0.35f;
            }
            if (Grounded != _wasGrounded) GroundedChanged?.Invoke(Grounded);
            _wasGrounded = Grounded;

            if (_wasDrifting && !_drifting && Grounded) _nitro.NotifyDriftExit();
            _wasDrifting = _drifting;
        }

        private bool RaycastWheels()
        {
            Vector3 origin = transform.position + Vector3.up * 0.25f;
            if (!UnityEngine.Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 1.0f,
                    UnityEngine.Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;
            return true;
        }

        private static float SurfaceGripFactor(bool grounded)
        {
            if (!grounded) return 0.1f;
            // Wet / ice adjustments are driven by RaceSession pushing a global multiplier.
            return SurfaceConditions.GlobalGripMultiplier; // 1.0 dry, ~0.78 wet, ~0.6 ice/sand
        }

        private void UpdateBodyAids(float accel, float dt)
        {
            float targetRoll = -_input.Steer * (0.028f + 0.030f * (1f - stats.handling)) * Mathf.Clamp01(SpeedKmh / 120f);
            float targetPitch = Mathf.Clamp(-accel * 0.0035f, -0.045f, 0.055f);
            _bodyRoll = Mathf.Lerp(_bodyRoll, targetRoll, 1f - Mathf.Exp(-6f * dt));
            _bodyPitch = Mathf.Lerp(_bodyPitch, targetPitch, 1f - Mathf.Exp(-6f * dt));
            bodyTransform.localRotation = Quaternion.Euler(_bodyPitch * Mathf.Rad2Deg, 0f, _bodyRoll * Mathf.Rad2Deg);

            // Spin wheels visually and place them at raycast height.
            float spin = SpeedKmh / 3.6f / Mathf.Max(0.05f, wheelRadius) * dt * Mathf.Rad2Deg;
            foreach (var wheel in new[] { wheelFL, wheelFR, wheelRL, wheelRR })
            {
                if (wheel == null) continue;
                wheel.Rotate(Vector3.right, spin, Space.Self);
                if (UnityEngine.Physics.Raycast(wheel.position + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 0.6f))
                {
                    Vector3 lp = wheel.localPosition;
                    wheel.localPosition = new Vector3(lp.x, wheel.parent.InverseTransformPoint(hit.point + Vector3.up * wheelRadius).y, lp.z);
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            if (impact > 6f)
            {
                damage = Mathf.Clamp01(damage + impact * 0.008f);
                EventBus.Publish(new CollisionImpact { VehicleId = vehicleId, Speed = impact });
            }
        }

        /// <summary>Reduced stats as damage accrues (handling & power fade).</summary>
        public VehicleStats EffectiveStats()
        {
            var s = stats;
            float wear = 1f - damage * 0.25f;
            s.acceleration *= wear;
            s.handling *= wear;
            s.topSpeedKmh *= 1f - damage * 0.1f;
            return s;
        }
    }

    /// <summary>Collision event payload for damage VFX / audio.</summary>
    public struct CollisionImpact
    {
        public string VehicleId;
        public float Speed;
    }

    /// <summary>Global surface conditions set by the race session (weather).</summary>
    public static class SurfaceConditions
    {
        public static float GlobalGripMultiplier = 1f;
    }
}
