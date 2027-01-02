using UnityEngine;
using UnityEngine.UI;
using Apex.Core;
using Apex.Racing;

namespace Apex.UI
{
    /// <summary>
    /// Race HUD: speed, gear, nitro bar with perfect-window flash, position, lap, timer,
    /// mode objective line and countdown overlay. Telemetry is pushed by the race coordinator.
    /// </summary>
    public sealed class HUDScreen : MonoBehaviour
    {
        private Panel _panel;
        private Text _speed, _unit, _gear, _position, _lap, _timer, _objective, _countdown, _modeLine;
        private Image _nitroFill, _nitroPerfectGlow;
        private GameObject _countdownGo;

        public static GameObject Create(UIManager ui)
        {
            var go = new GameObject("RaceHUD", typeof(RectTransform));
            go.transform.SetParent(ui.Root.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var hud = go.AddComponent<HUDScreen>();
            hud.Build(ui);
            return go;
        }

        private void Build(UIManager ui)
        {
            _panel = new Panel(gameObject, ui.Font);
            var root = (RectTransform)transform;

            // Top center: timer + lap
            _timer = _panel.AddText("Timer", "0:00.000", 54, TextAnchor.MiddleCenter, Color.white, FontStyle.Bold);
            Anchor((RectTransform)_timer.transform, new Vector2(0.5f, 0.945f), Vector2.zero, new Vector2(420f, 64f));
            _lap = _panel.AddText("Lap", "LAP 1/3", 24, TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.9f));
            Anchor((RectTransform)_lap.transform, new Vector2(0.5f, 0.885f), Vector2.zero, new Vector2(300f, 34f));

            // Top left: position
            _position = _panel.AddText("Position", "P1", 96, TextAnchor.UpperLeft, new Color(0.95f, 0.95f, 1f), FontStyle.Bold);
            Anchor((RectTransform)_position.transform, new Vector2(0.015f, 0.90f), Vector2.zero, new Vector2(300f, 120f));

            // Top right: pause button
            var pause = _panel.AddButton("Pause", "II", Vector2.zero, new Vector2(96f, 96f),
                () => EventBus.Publish(new PauseRequested()), new Color(0.1f, 0.1f, 0.15f, 0.8f), 40);
            Anchor((RectTransform)pause.transform, new Vector2(0.975f, 0.93f), Vector2.zero, new Vector2(96f, 96f));

            // Mode objective line (drift points / nitro seconds / checkpoints)
            _objective = _panel.AddText("Objective", "", 30, TextAnchor.MiddleCenter, new Color(1f, 0.75f, 0.25f), FontStyle.Bold);
            Anchor((RectTransform)_objective.transform, new Vector2(0.5f, 0.825f), Vector2.zero, new Vector2(900f, 44f));

            // Bottom right: speed + gear
            _speed = _panel.AddText("Speed", "0", 130, TextAnchor.LowerRight, Color.white, FontStyle.Bold);
            Anchor((RectTransform)_speed.transform, new Vector2(0.97f, 0.075f), Vector2.zero, new Vector2(360f, 150f));
            _unit = _panel.AddText("Unit", "KM/H", 24, TextAnchor.LowerRight, new Color(0.7f, 0.7f, 0.75f));
            Anchor((RectTransform)_unit.transform, new Vector2(0.985f, 0.035f), Vector2.zero, new Vector2(200f, 32f));
            _gear = _panel.AddText("Gear", "N", 60, TextAnchor.LowerRight, new Color(0.9f, 0.2f, 0.16f), FontStyle.Bold);
            Anchor((RectTransform)_gear.transform, new Vector2(0.795f, 0.075f), Vector2.zero, new Vector2(110f, 90f));

            // Bottom left: nitro bar
            var nitroBg = _panel.AddImage("NitroBg", new Vector2(0.115f, 0.075f), new Vector2(360f, 44f), new Color(0.08f, 0.08f, 0.12f, 0.9f));
            Anchor((RectTransform)nitroBg.transform, new Vector2(0.115f, 0.075f), Vector2.zero, new Vector2(360f, 44f));
            _nitroFill = _panel.AddImage("NitroFill", Vector2.zero, new Vector2(340f, 26f), new Color(0.15f, 0.75f, 1f, 1f));
            var nrt = (RectTransform)_nitroFill.transform;
            nrt.anchorMin = new Vector2(0.115f, 0.075f); nrt.anchorMax = new Vector2(0.115f, 0.075f);
            nrt.pivot = new Vector2(0f, 0.5f);
            nrt.anchoredPosition = new Vector2(-170f, 0f);
            nrt.sizeDelta = new Vector2(340f, 26f);
            _nitroPerfectGlow = _panel.AddImage("NitroPerfect", new Vector2(0.115f, 0.125f), new Vector2(360f, 10f), new Color(1f, 0.85f, 0.2f, 1f));
            _nitroPerfectGlow.gameObject.SetActive(false);

            // Countdown overlay
            _countdownGo = new GameObject("Countdown", typeof(RectTransform));
            _countdownGo.transform.SetParent(transform, false);
            var crt = (RectTransform)_countdownGo.transform;
            crt.anchorMin = Vector2.zero; crt.anchorMax = Vector2.one; crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
            _countdown = _panel.AddText("CountdownText", "3", 220, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.3f), FontStyle.Bold);
            _countdown.transform.SetParent(_countdownGo.transform, false);
            var textRt = (RectTransform)_countdown.transform;
            textRt.anchorMin = new Vector2(0.5f, 0.5f); textRt.anchorMax = new Vector2(0.5f, 0.5f);
            textRt.anchoredPosition = new Vector2(0f, 60f); textRt.sizeDelta = new Vector2(500f, 260f);
        }

        public void SetSpeed(float kmh) => _speed.text = Mathf.RoundToInt(kmh).ToString();
        public void SetGear(int gear) => _gear.text = gear <= 0 ? "R" : gear.ToString();
        public void SetPosition(int pos, int total) => _position.text = $"P{pos}<size=40>/{total}</size>";
        public void SetLap(int lap, int total) => _lap.text = $"LAP {lap}/{total}";
        public void SetTimer(float seconds) => _timer.text = FormatTime(seconds);
        public void SetObjective(string text) => _objective.text = text;
        public void SetNitro(float normalized, bool perfectWindowActive, bool nitroActive)
        {
            ((RectTransform)_nitroFill.transform).sizeDelta = new Vector2(340f * Mathf.Clamp01(normalized), 26f);
            _nitroFill.color = nitroActive ? new Color(0.45f, 0.95f, 1f) : new Color(0.15f, 0.75f, 1f);
            _nitroPerfectGlow.gameObject.SetActive(perfectWindowActive);
        }

        public void SetCountdown(int count)
        {
            _countdownGo.SetActive(true);
            _countdown.text = count > 0 ? count.ToString() : "GO!";
        }

        public void HideCountdown() => _countdownGo.SetActive(false);

        public static string FormatTime(float seconds)
        {
            int minutes = Mathf.FloorToInt(seconds / 60f);
            float rest = seconds - minutes * 60f;
            return $"{minutes}:{rest:00.000}";
        }

        private static void Anchor(RectTransform rt, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset; rt.sizeDelta = size;
        }

    }

    /// <summary>Published by the HUD pause button; the race coordinator shows the pause menu.</summary>
    public struct PauseRequested { }
}
