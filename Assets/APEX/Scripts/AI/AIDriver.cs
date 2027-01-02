using System.Collections.Generic;
using UnityEngine;
using Apex.Core;
using Apex.Racing;
using Apex.Physics;

namespace Apex.AI
{
    /// <summary>
    /// Personality-driven AI racer. Implements IApexVehicleInput so ApexVehicleController
    /// consumes it exactly like player input — no cheating physics, no teleporting.
    ///
    /// Behaviour model:
    ///   1. Racing line via the shared RacingSpline (arc-length tracked, re-anchored periodically).
    ///   2. Curvature-based target speed; brakes in proportion to corner severity.
    ///   3. Lane offset selection for overtakes (picks the side opposite the nearest opponent).
    ///   4. Nitro only on straights / behind rivals, gated by nitroAggression.
    ///   5. Personality quirks: mistake probability, late braking bias, defensive vs attacking line.
    ///   6. Limited rubber-band: ±(rubberBandLimit * 8%) top-speed nudge based on gap to player.
    /// </summary>
    [RequireComponent(typeof(ApexVehicleController))]
    public sealed class AIDriver : MonoBehaviour, IApexVehicleInput
    {
        [SerializeField] private RivalPersonality personality;
        private RacingSpline _spline;
        private ApexVehicleController _vehicle;
        private float _t;                    // arc-length position in spline param 0..1
        private float _anchorTimer;
        private float _mistakeTimer;
        private float _mistakeSteer;
        private float _laneOffset;           // -1..1 lateral, in road-width units
        private float _laneTimer;
        private Transform _nearestOpponent;
        private List<Transform> _opponents;
        private float _rubberBand;           // signed gap influence, -1..1
        private float _playerProgress;
        private float _selfProgress;

        public RivalPersonality Personality => personality;

        public void Setup(RacingSpline spline, RivalPersonality rival, float startParam,
                          List<Transform> opponents, Transform player)
        {
            _spline = spline;
            personality = rival;
            _t = startParam;
            _opponents = opponents;
            _nearestOpponent = null;
            _vehicle = GetComponent<ApexVehicleController>();
        }

        /// <summary>Replace the opponent set (e.g. once every car has spawned).</summary>
        public void SetOpponents(List<Transform> opponents)
        {
            _opponents = opponents;
        }

        /// <summary>Race session feeds the player's normalised progress 0..laps.. for rubber-banding.</summary>
        public void SetRaceProgress(float self, float player)
        {
            _selfProgress = self;
            _playerProgress = player;
            float gap = _playerProgress - _selfProgress; // >0 = player ahead
            float limit = personality != null ? personality.rubberBandLimit : 0.3f;
            _rubberBand = Mathf.Clamp(gap, -1.5f, 1.5f) / 1.5f * limit;
        }

        // ---- IApexVehicleInput ----
        public float Steer { get; private set; }
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public bool Handbrake { get; private set; }
        public bool Nitro { get; private set; }

        private void Update()
        {
            if (_spline == null || personality == null) return;
            float dt = Time.deltaTime;

            // Advance arc position; re-anchor twice a second.
            float speed = _vehicle != null ? _vehicle.SpeedKmh / 3.6f : 0f;
            _t = Mathf.Repeat(_t + speed * dt / Mathf.Max(1f, _spline.Length), 1f);
            _anchorTimer -= dt;
            if (_anchorTimer <= 0f)
            {
                _anchorTimer = 0.5f;
                _t = _spline.ClosestParameter(transform.position, 32);
            }

            // Look-ahead point scales with speed.
            float lookAheadT = Mathf.Repeat(_t + Mathf.Clamp(speed * 0.045f, 0.012f, 0.055f), 1f);
            Vector3 target = _spline.Sample(lookAheadT);

            // Lane offset management: drift to the outside of corners, inside for apex; overtake offsets.
            UpdateLaneOffset(dt, lookAheadT);
            Vector3 right = Vector3.Cross(Vector3.up, _spline.Tangent(lookAheadT)).normalized;
            target += right * (_laneOffset * 3.2f);

            // Steering: signed angle PD controller.
            Vector3 toTarget = target - transform.position;
            toTarget.y = 0f;
            float angle = Vector3.SignedAngle(transform.forward, toTarget, Vector3.up);
            float steer = Mathf.Clamp(angle * 0.028f - AngularVelocityY() * 0.06f, -1f, 1f);

            // Personality mistake: occasional steering disturbance.
            _mistakeTimer -= dt;
            if (_mistakeTimer <= 0f && Random.value < personality.mistakeProbability * 0.06f)
            {
                _mistakeTimer = 0.9f;
                _mistakeSteer = (Random.value < 0.5f ? -1f : 1f) * (0.35f + Random.value * 0.4f);
            }
            float mistake = _mistakeTimer > 0f ? _mistakeSteer * Mathf.Clamp01(_mistakeTimer / 0.9f) : 0f;
            steer += mistake;
            Steer = Mathf.Clamp(steer, -1f, 1f);

            // Speed planning: corner curvature -> target speed.
            float curvatureAhead = _spline.Curvature(lookAheadT);
            float lateralCap = 9.5f + personality.skillRating * 0.055f; // m/s² cornering capacity
            float cornerSpeed = curvatureAhead > 1e-4f ? Mathf.Sqrt(lateralCap / curvatureAhead) : float.MaxValue;
            float topSpeed = _vehicle != null ? _vehicle.Stats.topSpeedKmh / 3.6f : 60f;
            topSpeed *= 1f + _rubberBand * 0.08f;             // limited adaptive aid
            float targetSpeed = Mathf.Min(topSpeed, cornerSpeed * (1f + personality.brakingLateBias * 0.18f));

            float speedDelta = targetSpeed - speed;
            Brake = speedDelta < -1.5f ? Mathf.Clamp01(-speedDelta / 9f + 0.25f) : 0f;
            Throttle = speedDelta > 0.5f ? Mathf.Clamp01(speedDelta / 7f + 0.35f) : (Brake > 0f ? 0f : 0.18f);
            // Aggressive personalities brake later / throttle earlier.
            if (personality.brakingLateBias > 0.6f && Brake > 0f) Brake *= 0.82f;
            Handbrake = curvatureAhead > 0.045f && Steer * Mathf.Sign(angle) > 0.6f && speed > 18f
                        && personality.style == DrivingStyle.DriftSpecialist;

            // Nitro: straights or when hunting someone ahead; respect charge.
            bool straight = curvatureAhead < 0.006f;
            bool hunting = _nearestOpponent != null && Vector3.Dot(_nearestOpponent.position - transform.position, transform.forward) > 0f
                           && Vector3.Distance(_nearestOpponent.position, transform.position) < 26f;
            Nitro = personality.nitroAggression > 0.45f && straight &&
                    (_vehicle != null && _vehicle.Nitro.Charge > 35f) &&
                    (hunting || Random.value < personality.nitroAggression * 0.35f);
        }

        private float _laneTarget;
        private void UpdateLaneOffset(float dt, float lookAheadT)
        {
            _laneTimer -= dt;
            if (_laneTimer <= 0f)
            {
                _laneTimer = 1.4f;
                // Pick the lane with clear space; drift into overtake line when an opponent is close ahead.
                float curvature = _spline.Curvature(lookAheadT);
                _laneTarget = curvature > 0.02f ? -Mathf.Sign(_spline.Tangent(lookAheadT).x + 1e-3f) : 0f;
                if (_opponents != null)
                {
                    _nearestOpponent = null;
                    float best = float.MaxValue;
                    foreach (var opp in _opponents)
                    {
                        if (opp == null || opp == transform) continue;
                        Vector3 rel = opp.position - transform.position;
                        float fwd = Vector3.Dot(rel, transform.forward);
                        float dist = rel.magnitude;
                        if (fwd > 0f && dist < best) { best = dist; _nearestOpponent = opp; }
                    }
                    if (_nearestOpponent != null && best < 24f && personality.overtakePreference > 0.3f)
                    {
                        // Move to the opposite flank of the car ahead.
                        float side = Mathf.Sign(Vector3.Dot(_nearestOpponent.position - transform.position, transform.right));
                        _laneTarget = -Mathf.Sign(side == 0f ? 1f : side) * Mathf.Lerp(0.6f, 1f, personality.overtakePreference);
                    }
                }
            }
            _laneOffset = Mathf.Lerp(_laneOffset, _laneTarget, 1f - Mathf.Exp(-2.2f * dt));
        }

        private float AngularVelocityY()
        {
            // Signed yaw rate from the rigidbody.
            var rb = GetComponent<Rigidbody>();
            return rb != null ? rb.angularVelocity.y * Mathf.Rad2Deg : 0f;
        }
    }
}
