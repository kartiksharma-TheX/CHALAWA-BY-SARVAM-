using UnityEngine;

namespace Apex.CameraRig
{
    public enum CameraMode { Chase = 0, CloseChase = 1, Hood = 2, Cockpit = 3 }

    /// <summary>
    /// Procedural camera rig (no external package dependency, so it always compiles).
    /// Speed-based FOV, nitro punch, impact shake, garage/menu orbit and automatic
    /// finish-line cinematic orbit. Camera comfort is clamped — no unreadable cuts.
    /// </summary>
    public sealed class ApexCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private CameraMode mode = CameraMode.Chase;

        private Camera _camera;
        private float _shake;

        /// <summary>When true the rig does not drive the camera in LateUpdate (menu/garage orbit mode).</summary>
        public bool OrbitLocked { get; set; }

        public Camera Camera => _camera;
        public CameraMode Mode { get => mode; set => mode = value; }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (_camera == null) _camera = gameObject.AddComponent<Camera>();
            if (target == null)
            {
                var car = GameObject.Find("PlayerCar");
                if (car != null) target = car.transform;
            }
        }

        public void Configure(Transform followTarget, CameraMode startMode)
        {
            target = followTarget;
            mode = startMode;
        }

        /// <summary>Call every frame from any driver (uses LateUpdate internally).</summary>
        private void LateUpdate()
        {
            if (OrbitLocked || target == null) return;
            switch (mode)
            {
                case CameraMode.Chase: Follow(7.4f, 3.1f, 62f, 1.35f); break;
                case CameraMode.CloseChase: Follow(5.2f, 2.35f, 66f, 1.2f); break;
                case CameraMode.Hood: Locked(new Vector3(0f, 1.02f, 0.9f), 58f); break;
                case CameraMode.Cockpit: Locked(new Vector3(0f, 0.94f, 0.15f), 54f); break;
            }
        }

        private void Follow(float distance, float height, float baseFov, float speedFovGain)
        {
            float speed01 = Speed01();
            Vector3 desired = target.position
                - target.forward * distance
                + Vector3.up * height
                + target.right * (_shake * 0.6f * (Mathf.PerlinNoise(Time.time * 13f, 0.37f) - 0.5f))
                + Vector3.up * (_shake * 0.5f * (Mathf.PerlinNoise(0.11f, Time.time * 11f) - 0.5f));

            // Smooth position with critically-damped-ish lerp.
            float posLerp = 1f - Mathf.Exp(-7.5f * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, posLerp);

            Vector3 lookAt = target.position + target.forward * 4.5f + Vector3.up * 0.8f;
            Vector3 flatForward = (lookAt - transform.position).normalized;
            if (flatForward.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatForward), 1f - Mathf.Exp(-9f * Time.deltaTime));

            ApplyFov(baseFov + speed01 * 14f * speedFovGain);
            DecayShake();
        }

        private void Locked(Vector3 localOffset, float baseFov)
        {
            transform.position = target.TransformPoint(localOffset);
            transform.rotation = Quaternion.Slerp(transform.rotation,
                target.rotation * Quaternion.Euler(0f, 0f, 0f), 1f - Mathf.Exp(-14f * Time.deltaTime));
            ApplyFov(baseFov + Speed01() * 9f);
            DecayShake();
        }

        private float Speed01()
        {
            var rb = target.GetComponent<Rigidbody>();
            if (rb == null) return 0f;
            return Mathf.Clamp01(rb.linearVelocity.magnitude * 3.6f / 340f);
        }

        private void ApplyFov(float targetFov)
        {
            bool nitro = target.GetComponent<Apex.Physics.NitroSystem>()?.IsActive ?? false;
            float fov = targetFov + (nitro ? 9f : 0f);
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, fov, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        private void DecayShake() => _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 2.6f);

        /// <summary>Impact shake — call from collision events.</summary>
        public void AddShake(float amount) => _shake = Mathf.Min(1f, _shake + amount);

        /// <summary>Menu/garage orbit around the showcase car.</summary>
        public void OrbitAround(Transform orbitTarget, float radius, float height, float degreesPerSecond)
        {
            float a = Time.time * degreesPerSecond * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Sin(a) * radius, height, Mathf.Cos(a) * radius);
            transform.position = orbitTarget.position + offset;
            transform.LookAt(orbitTarget.position + Vector3.up * 0.6f);
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, 46f, 1f - Mathf.Exp(-3f * Time.deltaTime));
        }

        /// <summary>Cinematic finish-line sweep: slow dolly around the winning car.</summary>
        public void CinematicOrbit(Transform orbitTarget, float radius, float height, float degreesPerSecond)
        {
            OrbitAround(orbitTarget, radius, height, degreesPerSecond);
        }
    }
}
