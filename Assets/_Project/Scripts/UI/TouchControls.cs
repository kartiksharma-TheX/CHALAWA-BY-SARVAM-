using Chhalawa.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Chhalawa.UI
{
    /// <summary>
    /// On-screen controls for Android: a left thumb stick for movement, a right half-screen drag for
    /// looking, and buttons for interact, crouch and sprint. Writes PlayerInputState, which the
    /// first-person controller already reads, so no controller change is needed per platform.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        [Header("Stick")]
        [SerializeField] RectTransform _stickBase;
        [SerializeField] RectTransform _stickKnob;
        [SerializeField] float _stickRadius = 110f;

        [Header("Look")]
        [SerializeField] RectTransform _lookArea;
        [SerializeField] float _lookSensitivity = 0.18f;

        [Header("Buttons")]
        [SerializeField] Button _interact;
        [SerializeField] Button _crouch;
        [SerializeField] Button _sprint;

        [Header("Behaviour")]
        [SerializeField] bool _forceOnInEditor;

        Vector2 _stickValue;
        int _lookFingerId = -1;
        Vector2 _lastLookPos;
        bool _sprintHeld;
        bool _crouchHeld;

        bool Active => Application.isMobilePlatform || _forceOnInEditor;

        void Awake()
        {
            if (_interact != null) _interact.onClick.AddListener(() => PlayerInputState.InteractPressed = true);

            if (_crouch != null)
            {
                AddHold(_crouch, v => _crouchHeld = v);
            }

            if (_sprint != null)
            {
                AddHold(_sprint, v => _sprintHeld = v);
            }
        }

        void AddHold(Button button, System.Action<bool> setter)
        {
            var trigger = button.gameObject.AddComponent<EventTrigger>();

            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => setter(true));
            trigger.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => setter(false));
            trigger.triggers.Add(up);
        }

        void Update()
        {
            if (!Active)
            {
                PlayerInputState.Reset();
                return;
            }

            HandleStick();
            HandleLook();

            PlayerInputState.Move = _stickValue;
            PlayerInputState.Sprint = _sprintHeld;
            PlayerInputState.Crouch = _crouchHeld;
        }

        void HandleStick()
        {
            if (_stickBase == null || _stickKnob == null) return;

            Vector2 local;
            bool overStick = RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _stickBase, Input.mousePosition, null, out local);

            // Touch input drives this too: Unity maps the first touch to mousePosition on mobile.
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                overStick = RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _stickBase, t.position, null, out local);
            }

            if (overStick)
            {
                _stickValue = Vector2.ClampMagnitude(local / _stickRadius, 1f);
                _stickKnob.anchoredPosition = _stickValue * _stickRadius;
            }
            else if (_stickValue != Vector2.zero && Input.touchCount == 0 && !Input.GetMouseButton(0))
            {
                _stickValue = Vector2.Lerp(_stickValue, Vector2.zero, Time.deltaTime * 12f);
                if (_stickValue.magnitude < 0.05f) _stickValue = Vector2.zero;
                _stickKnob.anchoredPosition = _stickValue * _stickRadius;
            }
        }

        void HandleLook()
        {
            if (_lookArea == null) return;

            for (int i = 0; i < Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                if (!RectTransformUtility.RectangleContainsScreenPoint(_lookArea, touch.position, null)) continue;

                if (touch.phase == TouchPhase.Began)
                {
                    _lookFingerId = touch.fingerId;
                    _lastLookPos = touch.position;
                }
                else if (touch.fingerId == _lookFingerId && touch.phase == TouchPhase.Moved)
                {
                    PlayerInputState.LookDelta = (touch.position - _lastLookPos) * _lookSensitivity;
                    _lastLookPos = touch.position;
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    if (touch.fingerId == _lookFingerId) _lookFingerId = -1;
                }
            }

            if (Input.touchCount == 0) PlayerInputState.LookDelta = Vector2.zero;
        }
    }
}
