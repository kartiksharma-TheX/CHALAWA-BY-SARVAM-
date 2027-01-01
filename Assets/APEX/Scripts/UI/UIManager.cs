using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Apex.Core;

namespace Apex.UI
{
    /// <summary>
    /// Canvas bootstrapper + screen stack. Screens are constructed in code so every
    /// button is wired to a real handler at runtime — no dead buttons, ever.
    /// </summary>
    public sealed class UIManager : MonoBehaviour
    {
        private Canvas _canvas;
        private RectTransform _safeRoot;
        private readonly Stack<GameObject> _backStack = new Stack<GameObject>();
        private GameObject _current;
        private Font _font;

        public static UIManager Instance { get; private set; }

        /// <summary>Assigned by the bootstrap: invoked when the player picks an event.</summary>
        public Func<string, Apex.Racing.RaceMode, int, bool> OnEventSelected;
        public Action OnQuitToMenuRequested;

        private void Awake()
        {
            Instance = this;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont("Arial", 24);
            BuildCanvas();
        }

        private void Start()
        {
            ShowMainMenu();
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("ApexUICanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                var module = es.AddComponent<StandaloneInputModule>();
            }

            _safeRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            _safeRoot.SetParent(canvasGo.transform, false);
            _safeRoot.anchorMin = Vector2.zero;
            _safeRoot.anchorMax = Vector2.one;
            _safeRoot.offsetMin = Vector2.zero;
            _safeRoot.offsetMax = Vector2.zero;
            ApplySafeArea();
        }

        private void ApplySafeArea()
        {
            var sa = Screen.safeArea;
            var canvasSize = new Vector2(Screen.width, Screen.height);
            _safeRoot.anchorMin = new Vector2(sa.xMin / canvasSize.x, sa.yMin / canvasSize.y);
            _safeRoot.anchorMax = new Vector2(sa.xMax / canvasSize.x, sa.yMax / canvasSize.y);
            _safeRoot.offsetMin = Vector2.zero;
            _safeRoot.offsetMax = Vector2.zero;
        }

        public Font Font => _font;

        public GameObject Root => _safeRoot.gameObject;

        // ---------- Screen primitives ----------

        public Panel MakePanel(string name, Color? color = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_safeRoot, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color ?? new Color(0.03f, 0.03f, 0.045f, 0.96f);
            return new Panel(go, _font);
        }

        public void ShowScreen(GameObject screen, bool pushBack = false)
        {
            if (_current != null)
            {
                if (pushBack) _backStack.Push(_current);
                _current.SetActive(false);
            }
            _current = screen;
            screen.SetActive(true);
        }

        public void ShowMainMenu()
        {
            _backStack.Clear();
            var screen = MenuScreens.BuildMainMenu(this);
            ShowScreen(screen);
        }

        public void GoBack()
        {
            if (_backStack.Count == 0) { ShowMainMenu(); return; }
            var prev = _backStack.Pop();
            ShowScreen(prev);
        }

        public void ClearBackStack() => _backStack.Clear();
    }

    /// <summary>Small helper wrapper for constructing UGUI widgets in code.</summary>
    public sealed class Panel
    {
        public readonly GameObject GameObject;
        private readonly Font _font;
        public RectTransform Rect => (RectTransform)GameObject.transform;

        public Panel(GameObject go, Font font) { GameObject = go; _font = font; }

        public Text AddText(string name, string content, int size, TextAnchor anchor = TextAnchor.MiddleCenter,
            Color? color = null, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(GameObject.transform, false);
            var text = go.GetComponent<Text>();
            text.font = _font;
            text.text = content;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color ?? Color.white;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public Button AddButton(string name, string label, Vector2 anchor, Vector2 size, Action onClick,
            Color? bg = null, int fontSize = 34)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(GameObject.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchor;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = bg ?? new Color(0.10f, 0.10f, 0.14f, 0.98f);
            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(0.22f, 0.22f, 0.30f);
            colors.pressedColor = new Color(0.75f, 0.10f, 0.10f);
            colors.selectedColor = new Color(0.18f, 0.18f, 0.26f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            var txt = AddText("Label", label, fontSize, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            var trt = (RectTransform)txt.transform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 4f); trt.offsetMax = new Vector2(-8f, -4f);
            return btn;
        }

        public Image AddImage(string name, Vector2 anchor, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(GameObject.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchor;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        public Slider AddSlider(string name, Vector2 anchor, Vector2 size, float value, Action<float> onChanged)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(GameObject.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = anchor; rt.sizeDelta = size;
            var slider = go.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;

            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            var bgRt = (RectTransform)bg.transform;
            bgRt.anchorMin = new Vector2(0f, 0.25f); bgRt.anchorMax = new Vector2(1f, 0.75f);
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.2f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            var fa = (RectTransform)fillArea.transform;
            fa.anchorMin = new Vector2(0f, 0.25f); fa.anchorMax = new Vector2(1f, 0.75f);
            fa.offsetMin = new Vector2(4f, 0f); fa.offsetMax = new Vector2(-4f, 0f);

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            var fillRt = (RectTransform)fill.transform;
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = new Vector2(1f, 1f);
            fillRt.offsetMin = Vector2.zero; fillRt.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = new Color(0.80f, 0.10f, 0.10f);
            slider.fillRect = fillRt;
            slider.targetGraphic = bg.GetComponent<Image>();
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = Mathf.Clamp01(value);
            if (onChanged != null) slider.onValueChanged.AddListener(v => onChanged(v));
            return slider;
        }

        public void AddToggle(string name, string label, Vector2 anchor, bool value, Action<bool> onChanged, int fontSize = 30)
        {
            var btn = AddButton(name, (value ? "[X] " : "[  ] ") + label, anchor, new Vector2(560f, 64f),
                null, new Color(0.10f, 0.10f, 0.14f), fontSize);
            bool state = value;
            var labelText = btn.GetComponentInChildren<Text>();
            btn.onClick.AddListener(() =>
            {
                state = !state;
                labelText.text = (state ? "[X] " : "[  ] ") + label;
                onChanged?.Invoke(state);
            });
        }
    }
}
