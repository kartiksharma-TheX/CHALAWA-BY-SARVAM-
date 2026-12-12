using System;
using Chhalawa.Core;
using Chhalawa.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Chhalawa.Player
{
    /// <summary>
    /// Full-body first person: walk, sprint, crouch, lean. Footsteps fire on the foot-plant frame,
    /// never on a timer (GDD 16.4). Cold slows interaction but never kills.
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

        [Header("Footsteps")]
        [SerializeField] float _stepDistance = 0.78f;
        [SerializeField] LayerMask _groundMask = ~0;

        CharacterController _controller;
        InteractionProbe _probe;
        WarmthSystem _warmth;

        InputAction _move, _look, _sprint, _crouch, _lean, _interact;
        Vector3 _velocity;
        float _stamina;
        float _yaw, _pitch;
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
            BuildActions();
        }

        void BuildActions()
        {
            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                 .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                 .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddBinding("<Gamepad>/leftStick");

            _look = new InputAction("Look", InputActionType.Value);
            _look.AddBinding("<Mouse>/delta");
            _look.AddBinding("<Gamepad>/rightStick");

            _sprint = new InputAction("Sprint", binding: "<Keyboard>/leftShift");
            _crouch = new InputAction("Crouch", binding: "<Keyboard>/leftCtrl");
            _lean = new InputAction("Lean", InputActionType.Value);
            _lean.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/q").With("Positive", "<Keyboard>/e");
            _interact = new InputAction("Interact", binding: "<Keyboard>/e");
        }

        void OnEnable()
        {
            _move.Enable(); _look.Enable(); _sprint.Enable();
            _crouch.Enable(); _lean.Enable(); _interact.Enable();
        }

        void OnDisable()
        {
            _move.Disable(); _look.Disable(); _sprint.Disable();
            _crouch.Disable(); _lean.Disable(); _interact.Disable();
        }

        void Update()
        {
            var settings = ServiceLocator.TryGet<GameSettings>(out var s) ? s : GameSettings.Defaults();
            HandleLook(settings);
            HandleMove(settings);
            HandleLean(settings);
            HandleCrouch();
            HandleInteract();
        }

        void HandleLook(GameSettings settings)
        {
            Vector2 delta = _look.ReadValue<Vector2>() * 0.08f;
            _yaw += delta.x;
            _pitch = Mathf.Clamp(_pitch - delta.y, -85f, 85f);

            float shake = settings.ReduceCameraShake ? 0f : 1f;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (_camera != null)
                _camera.localRotation = Quaternion.Euler(_pitch * shake, 0f, _currentLean * -_leanRoll);
        }

        void HandleMove(GameSettings settings)
        {
            Vector2 input = _move.ReadValue<Vector2>();
            Vector3 wish = transform.right * input.x + transform.forward * input.y;
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            bool wantsSprint = _sprint.IsPressed() && input.y > 0.1f && !_crouching && _stamina > 1f;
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
                return hit.collider.sharedMesh != null ? hit.collider.tag : "snow";
            return "snow";
        }

        void HandleLean(GameSettings settings)
        {
            float input = _lean.ReadValue<float>();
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
            bool wants = _crouch.IsPressed();
            if (wants == _crouching) return;
            _crouching = wants;
            _controller.height = _crouching ? _crouchHeight : _standHeight;
            _controller.center = new Vector3(0f, _controller.height * 0.5f, 0f);
            CrouchChanged?.Invoke(_crouching);
        }

        void HandleInteract()
        {
            if (_probe == null || !_interact.WasPressedThisFrame()) return;
            float speed = _warmth != null ? _warmth.InteractionSpeedMultiplier : 1f;
            _probe.TryInteract(speed);
        }
    }
}
