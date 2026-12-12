using Chhalawa.Core;
using Chhalawa.Platform;
using UnityEngine;
using UnityEngine.UI;

namespace Chhalawa.UI
{
    /// <summary>Binds GameSettings to real controls and applies them live (GDD 15.1).</summary>
    public class SettingsMenu : MonoBehaviour
    {
        [Header("Voice and text")]
        [SerializeField] Dropdown _voice;
        [SerializeField] Dropdown _subtitles;
        [SerializeField] Slider _subtitleSize;

        [Header("Accessibility")]
        [SerializeField] Slider _headBob;
        [SerializeField] Toggle _soundCaptions;
        [SerializeField] Toggle _directionalAudio;
        [SerializeField] Toggle _reduceShake;
        [SerializeField] Toggle _flickerCap;
        [SerializeField] Slider _uiScale;

        GameSettings _settings;

        void OnEnable()
        {
            _settings = ServiceLocator.TryGet<GameSettings>(out var s) ? s : GameSettings.Defaults();
            Refresh();
            Hook(true);
        }

        void OnDisable() => Hook(false);

        void Hook(bool on)
        {
            if (_voice != null) { if (on) _voice.onValueChanged.AddListener(OnVoice); else _voice.onValueChanged.RemoveListener(OnVoice); }
            if (_subtitles != null) { if (on) _subtitles.onValueChanged.AddListener(OnSubtitles); else _subtitles.onValueChanged.RemoveListener(OnSubtitles); }
            if (_headBob != null) { if (on) _headBob.onValueChanged.AddListener(OnHeadBob); else _headBob.onValueChanged.RemoveListener(OnHeadBob); }
            if (_soundCaptions != null) { if (on) _soundCaptions.onValueChanged.AddListener(OnCaptions); else _soundCaptions.onValueChanged.RemoveListener(OnCaptions); }
        }

        void Refresh()
        {
            if (_voice != null) _voice.value = (int)_settings.Voice;
            if (_subtitles != null) _subtitles.value = (int)_settings.Subtitles;
            if (_subtitleSize != null) _subtitleSize.value = _settings.SubtitleSize;
            if (_headBob != null) _headBob.value = _settings.HeadBob;
            if (_soundCaptions != null) _soundCaptions.isOn = _settings.SoundCaptions;
            if (_directionalAudio != null) _directionalAudio.isOn = _settings.DirectionalAudioIndicator;
            if (_reduceShake != null) _reduceShake.isOn = _settings.ReduceCameraShake;
            if (_flickerCap != null) _flickerCap.isOn = _settings.FlickerCapped;
            if (_uiScale != null) _uiScale.value = _settings.UiScale;
        }

        void OnVoice(int value)
        {
            var wanted = (VoiceLanguage)value;

            // Hindi needs the 37 MB pack; fall back instead of going silent.
            if (wanted == VoiceLanguage.Hindi &&
                ServiceLocator.TryGet<PlatformServices>(out var platform) &&
                !platform.VoicePacks.IsHindiInstalled)
            {
                Debug.Log("[Settings] Hindi voice not installed; keeping English.");
                if (_voice != null) _voice.value = (int)VoiceLanguage.English;
                return;
            }

            _settings.Voice = wanted;
            _settings.LanguageChosenByPlayer = true;
        }

        void OnSubtitles(int value) { _settings.Subtitles = (SubtitleLanguage)value; _settings.LanguageChosenByPlayer = true; }
        void OnHeadBob(float value) => _settings.HeadBob = value;
        void OnCaptions(bool value) => _settings.SoundCaptions = value;
    }
}
