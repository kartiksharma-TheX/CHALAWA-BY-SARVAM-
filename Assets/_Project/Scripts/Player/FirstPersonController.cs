using System;
using Chhalawa.Core;
using Chhalawa.Interaction;
using UnityEngine;

namespace Chhalawa.Player
{
    /// <summary>
    /// Full-body first person: walk, sprint, crouch, lean. Footsteps fire on the foot-plant frame,
    /// never on a timer (GDD 16.4). Cold slows interaction but never kills.
    /// Uses the legacy Input class on purpose: no package dependency, so the build cannot break
    /// on an Input System version, and the project ships without an .inputactions asset.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Speeds")]
        [SerializeField] float _walkSpeed = 2.4f;
        [SerializeField] float _sprintSpeed = 4.6f;
        [SerializeField] float _crouchSpeed = 1.3f;
        [SerializeField] float _acceleration = 12f;

        [Header("Stamina")]
        [SerializeField] float _maxStamina = 100f;
        [SerializeField] float _sprintDrain = 18f;
        [SerializeField] float _staminaRegen = 12f;

        [Header("Body")]
        [SerializeField] float _standHeight = 1.8f;
        [SerializeField] float _crouchHeight = 1.2f;
        [SerializeField] float _leanOffset = 0.35f;
        [SerializeField] float _leanRoll = 6f;
        [SerializeField] Transform _camera;
        [SerializeField] float _lookSensitivity = 2.2f;

        [Header("Footsteps")]
        [SerializeField] float _stepDistance = 0.78f;
        [SerializeField] LayerMask _groundMask = ~0;

        CharacterController _controller;
        InteractionProbe _probe;
        WarmthSystem _warmth;

        Vector3 _velocity;
        float _stamina;
        float _yaw;
        float _pitch;
        float _distanceSinceStep;
        float _currentLean;
        bool _crouching;

        public event Action<string> Footstep;
        public event Action<bool> CrouchChanged;
        public bool IsSprinting { get; private set; }
        public float Stamina01 => _stamina / _maxStamina;

        void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _probe = GetComponent<InteractionProbe>();
            _warmth = GetComponent<WarmthSystem>();
            _stamina = _maxStamina;
            _yaw = transform.eulerAngles.y;
        }

        void Update()
        {
            var settings = ServiceLocator.TryGet<GameSettings>(out var s) ? s : GameSettings.Defaults();

            FeedDesktopInput();
            HandleLook(settings);
            HandleMove(settings);
            HandleLean();
            HandleCrouch();

            if (_probe != null && PlayerInputState.ConsumeInteract())
            {
                float speed = _warmth != null ? _warmth.InteractionSpeedMultiplier : 1f;
                _probe.TryInteract(speed);
            }
        }

        /// <summary>Desktop writes the same fields the touch layer writes, so one path drives both.</summary>
        void FeedDesktopInput()
        {
            if (Application.isMobilePlatform) return;

            PlayerInputState.Move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            PlayerInputState.LookDelta = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * _lookSensitivity;
            PlayerInputState.Sprint = Input.GetKey(KeyCode.LeftShift);
            PlayerInputState.Crouch = Input.GetKey(KeyCode.LeftControl);
            if (Input.GetKeyDown(KeyCode.E)) PlayerInputState.InteractPressed = true;
        }

        void HandleLook(GameSettings settings)
        {
            float mx = PlayerInputState.LookDelta.x;
            float my = PlayerInputState.LookDelta.y;

            _yaw += mx;
            _pitch = Mathf.Clamp(_pitch - my, -85f, 85f);

            float shake = settings.ReduceCameraShake ? 0f : 1f;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (_camera != null)
                _camera.localRotation = Quaternion.Euler(_pitch * shake, 0f, _currentLean * -_leanRoll);
        }

        void HandleMove(GameSettings settings)
        {
            float h = PlayerInputState.Move.x;
            float v = PlayerInputState.Move.y;
            Vector3 wish = transform.right * h + transform.forward * v;
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            bool wantsSprint = PlayerInputState.Sprint && v > 0.1f && !_crouching && _stamina > 1f;
            IsSprinting = wantsSprint;

            _stamina = wantsSprint
                ? Mathf.Max(0f, _stamina - _sprintDrain * Time.deltaTime)
                : Mathf.Min(_maxStamina, _stamina + _staminaRegen * Time.deltaTime);

            float speed = _crouching ? _crouchSpeed : (wantsSprint ? _sprintSpeed : _walkSpeed);
            Vector3 target = wish * speed;
            _velocity = Vector3.MoveTowards(_velocity, target, _acceleration * Time.deltaTime);

            Vector3 motion = _velocity;
            motion.y = _controller.isGrounded ? -2f : -9.81f;
            _controller.Move(motion * Time.deltaTime);

            float bob = Mathf.Sin(Time.time * 8f) * 0.012f * settings.HeadBob * _velocity.magnitude;
            if (_camera != null)
            {
                var local = _camera.localPosition;
                local.y = _standHeight - 0.25f + bob;
                _camera.localPosition = local;
            }

            _distanceSinceStep += new Vector2(_velocity.x, _velocity.z).magnitude * Time.deltaTime;
            if (_distanceSinceStep >= _stepDistance)
            {
                _distanceSinceStep = 0f;
                Footstep?.Invoke(SurfaceUnderFeet());
            }
        }

        string SurfaceUnderFeet()
        {
            if (Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out var hit, 2f, _groundMask))
                return string.IsNullOrEmpty(hit.collider.tag) ? "snow" : hit.collider.tag;
            return "snow";
        }

        void HandleLean()
        {
            float input = 0f;
            if (Input.GetKey(KeyCode.Q)) input -= 1f;
            if (Input.GetKey(KeyCode.R)) input += 1f;

            _currentLean = Mathf.MoveTowards(_currentLean, input * _leanOffset, 4f * Time.deltaTime);
            if (_camera != null)
            {
                var local = _camera.localPosition;
                local.x = _currentLean;
                _camera.localPosition = local;
            }
        }

        void HandleCrouch()
        {
            bool wants = PlayerInputState.Crouch;
            if (wants == _crouching) return;

            _crouching = wants;
            _controller.height = _crouching ? _crouchHeight : _standHeight;
            _controller.center = new Vector3(0f, _controller.height * 0.5f, 0f);
            CrouchChanged?.Invoke(_crouching);
        }
    }
}
