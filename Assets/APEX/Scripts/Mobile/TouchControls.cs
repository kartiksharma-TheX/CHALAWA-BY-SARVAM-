using UnityEngine;
using UnityEngine.EventSystems;
using Apex.Physics;

namespace Apex.Mobile
{
    /// <summary>
    /// On-screen touch controls. Left side: steer left/right. Right side: brake, nitro,
    /// handbrake, gas. Tilt steering as an optional mode. All buttons write into a shared
    /// TouchVehicleInput consumed by ApexVehicleController via IApexVehicleInput.
    /// Buttons are created at runtime; layout variants (default/lefty/compact/minimal)
    /// are honoured from settings.
    /// </summary>
    public static class TouchControls
    {
        public static TouchVehicleInput Build(Transform parent, string layout)
        {
            var input = new TouchVehicleInput();
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.AddComponent<StandaloneInputModule>();
            }

            var canvasGo = new GameObject("TouchControlsCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            bool lefty = layout == "lefty";
            bool compact = layout == "compact" || layout == "minimal";
            float steerY = compact ? -330f : -300f;
            float steerSize = compact ? 150f : 210f;
            float gap = compact ? 30f : 60f;

            // ---- Steering (left side, mirrored for lefty) ----
            float leftBase = lefty ? 1f : 0f;
            float steerAnchorX = lefty ? 0.975f : 0.025f;
            float dirSign = lefty ? -1f : 1f;
            MakeButton(canvasGo.transform, "SteerLeft", lefty ? ">" : "<", new Vector2(steerAnchorX, 0.16f),
                new Vector2(steerSize, steerSize), lefty ? new Vector2(-steerSize * 0.62f * -dirSign, steerY) : new Vector2(steerSize * 0.62f, steerY),
                held => input.SteerLeft = held, steerSize * 0.5f);
            MakeButton(canvasGo.transform, "SteerRight", lefty ? "<" : ">", new Vector2(steerAnchorX, 0.16f),
                new Vector2(steerSize, steerSize), lefty ? new Vector2(steerSize * 0.62f, steerY) : new Vector2(steerSize * 1.9f, steerY),
                held => input.SteerRight = held, steerSize * 0.5f);

            // ---- Pedals (right side, mirrored for lefty) ----
            float pedalX = lefty ? 0.025f : 0.975f;
            MakeButton(canvasGo.transform, "Gas", "GAS", new Vector2(pedalX, 0.14f),
                new Vector2(190f, 240f), lefty ? new Vector2(130f, -330f) : new Vector2(-130f, -330f),
                held => input.Gas = held, 54f);
            MakeButton(canvasGo.transform, "Brake", "BRAKE", new Vector2(pedalX, 0.14f),
                new Vector2(160f, 190f), lefty ? new Vector2(330f, -345f) : new Vector2(-330f, -345f),
                held => input.BrakeHeld = held, 44f);
            MakeButton(canvasGo.transform, "Handbrake", "DRIFT", new Vector2(pedalX, 0.30f),
                new Vector2(150f, 120f), lefty ? new Vector2(120f, -160f) : new Vector2(-120f, -160f),
                held => input.HandbrakeHeld = held, 34f);
            if (layout != "minimal")
            {
                MakeButton(canvasGo.transform, "Nitro", "N2O", new Vector2(pedalX, 0.30f),
                    new Vector2(190f, 120f), lefty ? new Vector2(330f, -160f) : new Vector2(-330f, -160f),
                    held => input.NitroHeld = held, 44f, new Color(0.05f, 0.35f, 0.85f, 0.92f));
            }
            return input;
        }

        private static void MakeButton(Transform parent, string name, string label, Vector2 anchor,
            Vector2 size, Vector2 offset, System.Action<bool> setHeld, float fontSize, Color? color = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button), typeof(TouchHoldButton));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;
            go.GetComponent<UnityEngine.UI.Image>().color = color ?? new Color(0.08f, 0.08f, 0.12f, 0.72f);
            var btn = go.GetComponent<UnityEngine.UI.Button>();
            var hold = go.GetComponent<TouchHoldButton>();
            hold.OnHoldChanged = setHeld;

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            txtGo.transform.SetParent(go.transform, false);
            var trt = (RectTransform)txtGo.transform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            var txt = txtGo.GetComponent<UnityEngine.UI.Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = label;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.fontSize = Mathf.RoundToInt(fontSize);
            txt.color = Color.white;
            txt.fontStyle = FontStyle.Bold;
            txt.raycastTarget = false;
        }
    }

    /// <summary>Button that reports press-and-hold state (racing pedals are held, not tapped).</summary>
    public sealed class TouchHoldButton : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public System.Action<bool> OnHoldChanged;
        private bool _held;

        public void OnPointerDown(UnityEngine.EventSystems.PointerEventData eventData) => Set(true);
        public void OnPointerUp(UnityEngine.EventSystems.PointerEventData eventData) => Set(false);
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData) => Set(false);

        private void Set(bool value)
        {
            if (_held == value) return;
            _held = value;
            OnHoldChanged?.Invoke(value);
        }

        private void OnDisable() => Set(false);
    }

    /// <summary>Runtime-fed vehicle input consumed by ApexVehicleController.</summary>
    public sealed class TouchVehicleInput : IApexVehicleInput
    {
        public bool SteerLeft, SteerRight, Gas, BrakeHeld, HandbrakeHeld, NitroHeld;
        private float _tiltSteer;

        public void SetTilt(float value) => _tiltSteer = Mathf.Clamp(value, -1f, 1f);
        public bool TiltEnabled { get; set; }

        public float Steer
        {
            get
            {
                float digital = (SteerRight ? 1f : 0f) - (SteerLeft ? 1f : 0f);
                return TiltEnabled && Mathf.Abs(_tiltSteer) > 0.08f ? _tiltSteer : digital;
            }
        }
        public float Throttle => Gas ? 1f : 0f;
        public float Brake => BrakeHeld ? 1f : 0f;
        public bool Handbrake => HandbrakeHeld;
        public bool Nitro => NitroHeld;
    }

    /// <summary>Reads the accelerometer (UnityEngine.Input.acceleration, available with Both input handlers).</summary>
    public sealed class TiltReader : MonoBehaviour
    {
        public TouchVehicleInput Input;
        [Range(1f, 3f)] public float Sensitivity = 1.6f;
        private void Update()
        {
            if (Input == null || !Input.TiltEnabled) return;
            Input.SetTilt(UnityEngine.Input.acceleration.x * Sensitivity);
        }
    }
}
