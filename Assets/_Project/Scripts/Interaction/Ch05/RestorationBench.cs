using System;
using System.Collections;
using Chhalawa.Core;
using UnityEngine;

namespace Chhalawa.Interaction.Ch05
{
    /// <summary>
    /// The Chapter 5 emotional peak, played rather than watched: the player scrubs a 41 second
    /// clip and isolates the 800-3000 Hz band to hear Tara over the wind (GDD 7.5).
    /// There is no fail state, only a slower path to the same sentence.
    /// </summary>
    public class RestorationBench : MonoBehaviour, IInteractable
    {
        [SerializeField] AudioSource _source;
        [SerializeField] AudioClip _rawClip;
        [SerializeField] AudioSource _voiceSource;
        [SerializeField] AudioClip _restoredLine;
        [SerializeField] float _clipSeconds = 41f;
        [SerializeField] float _cleanBandLow = 800f;
        [SerializeField] float _cleanBandHigh = 3000f;

        float _bandLow = 120f;
        float _bandHigh = 8000f;
        float _position;
        bool _playing;
        bool _restored;

        public string Prompt => _restored ? "Sun liya" : "Tape chalao";
        public bool CanInteract => !_playing;
        public bool IsRestored => _restored;
        public float Progress => _clipSeconds <= 0f ? 0f : Mathf.Clamp01(_position / _clipSeconds);

        public event Action Restored;

        public void Interact(float speedMultiplier) => Play();

        public void Play()
        {
            if (_playing || _restored) return;
            StartCoroutine(Run());
        }

        public void SetBand(float lowHz, float highHz)
        {
            _bandLow = Mathf.Clamp(lowHz, 80f, 12000f);
            _bandHigh = Mathf.Clamp(highHz, _bandLow + 100f, 16000f);
            ApplyFilter();
        }

        public void Scrub(float normalised)
        {
            _position = Mathf.Clamp01(normalised) * _clipSeconds;
            if (_source != null && _source.clip != null)
                _source.time = Mathf.Min(_position, _source.clip.length - 0.05f);
        }

        void ApplyFilter()
        {
            if (_source == null) return;
            var filter = _source.GetComponent<AudioLowPassFilter>();
            if (filter != null) filter.cutoffFrequency = _bandHigh;
        }

        IEnumerator Run()
        {
            _playing = true;

            if (_source != null && _rawClip != null)
            {
                _source.clip = _rawClip;
                _source.loop = false;
                _source.Play();
            }

            ApplyFilter();

            while (_source != null && _source.isPlaying)
            {
                _position = _source.time;
                yield return null;
            }

            _playing = false;

            // The band has to be inside the voice range for the words to be intelligible.
            if (_bandLow >= _cleanBandLow * 0.5f && _bandHigh <= _cleanBandHigh * 1.5f)
            {
                _restored = true;

                if (_voiceSource != null && _restoredLine != null)
                {
                    _voiceSource.clip = _restoredLine;
                    _voiceSource.Play();
                    yield return new WaitForSeconds(_restoredLine.length);
                }

                Restored?.Invoke();
            }
            else
            {
                Debug.Log("[Bench] the band is wrong; the words are still buried. Try again.");
            }
        }
    }
}
