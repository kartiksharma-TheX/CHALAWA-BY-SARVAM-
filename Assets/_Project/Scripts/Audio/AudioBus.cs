using Chhalawa.Core;
using UnityEngine;
using UnityEngine.Audio;

namespace Chhalawa.Audio
{
    /// <summary>Master, voice, SFX, music and radio buses, plus Quiet Mode limiting (GDD 14).</summary>
    public class AudioBus : MonoBehaviour
    {
        [SerializeField] AudioMixer _mixer;
        [SerializeField] AudioMixerGroup _voice;
        [SerializeField] AudioMixerGroup _sfx;
        [SerializeField] AudioMixerGroup _music;
        [SerializeField] AudioMixerGroup _radio;

        public AudioMixerGroup Voice => _voice;
        public AudioMixerGroup Sfx => _sfx;
        public AudioMixerGroup Music => _music;
        public AudioMixerGroup Radio => _radio;

        public void SetVolume(string parameter, float linear01)
        {
            if (_mixer == null || string.IsNullOrEmpty(parameter)) return;
            float db = linear01 <= 0.0001f ? -80f : Mathf.Log10(Mathf.Clamp01(linear01)) * 20f;
            _mixer.SetFloat(parameter, db);
        }

        /// <summary>Quiet Mode caps transient peaks so a jumpscare cannot clip a headphone user.</summary>
        public void SetQuietMode(bool enabled)
        {
            if (_mixer == null) return;
            _mixer.SetFloat("LimiterThreshold", enabled ? -12f : -1f);
        }

        /// <summary>Ducks everything under a dialogue line so the words always sit on top.</summary>
        public void DuckForDialogue(bool speaking)
        {
            if (_mixer == null) return;
            _mixer.SetFloat("MusicDuck", speaking ? -9f : 0f);
            _mixer.SetFloat("AmbienceDuck", speaking ? -5f : 0f);
        }
    }
}
