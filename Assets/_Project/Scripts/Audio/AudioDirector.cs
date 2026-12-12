using Chhalawa.AI;
using Chhalawa.Core;
using UnityEngine;

namespace Chhalawa.Audio
{
    /// <summary>
    /// Owns the beds: an explore loop, a tension layer and a chase layer, crossfaded by the
    /// Tension Director band, plus footsteps on the foot-plant event (GDD 14).
    /// One director per scene, clips assigned at build time.
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        [Header("Beds")]
        [SerializeField] AudioClip _exploreBed;
        [SerializeField] AudioClip _tensionBed;
        [SerializeField] AudioClip _chaseBed;
        [SerializeField] AudioClip _ambience;

        [Header("Footsteps")]
        [SerializeField] AudioClip[] _snowSteps;
        [SerializeField] AudioClip[] _woodSteps;
        [SerializeField] AudioClip[] _slateSteps;

        [Header("Mix")]
        [SerializeField] float _fadeSpeed = 0.6f;

        AudioSource _explore;
        AudioSource _tension;
        AudioSource _chase;
        AudioSource _ambienceSource;
        AudioSource _steps;
        TensionDirector _director;
        int _stepIndex;

        void Awake()
        {
            _explore = MakeSource("bed_explore", _exploreBed, true, 0.35f);
            _tension = MakeSource("bed_tension", _tensionBed, true, 0f);
            _chase = MakeSource("bed_chase", _chaseBed, true, 0f);
            _ambienceSource = MakeSource("ambience", _ambience, true, 0.25f);
            _steps = MakeSource("steps", null, false, 0.8f);

            _director = FindObjectOfType<TensionDirector>();
        }

        AudioSource MakeSource(string name, AudioClip clip, bool loop, float volume)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.volume = volume;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            if (loop && clip != null) source.Play();
            return source;
        }

        void Update()
        {
            if (_director == null) return;

            float targetExplore = 0f, targetTension = 0f, targetChase = 0f;

            switch (_director.Band)
            {
                case TensionBand.Calm:
                case TensionBand.Unease:
                    targetExplore = 0.35f;
                    break;
                case TensionBand.Pressure:
                    targetExplore = 0.12f;
                    targetTension = 0.45f;
                    break;
                case TensionBand.Hunt:
                    targetTension = 0.15f;
                    targetChase = 0.6f;
                    break;
            }

            Fade(_explore, targetExplore);
            Fade(_tension, targetTension);
            Fade(_chase, targetChase);
        }

        void Fade(AudioSource source, float target)
        {
            if (source == null) return;
            source.volume = Mathf.MoveTowards(source.volume, target, _fadeSpeed * Time.deltaTime);
        }

        /// <summary>Called by the player controller's Footstep event with the surface tag.</summary>
        public void PlayFootstep(string surface)
        {
            var bank = surface switch
            {
                "wood" => _woodSteps,
                "slate" => _slateSteps,
                _ => _snowSteps
            };

            if (bank == null || bank.Length == 0 || _steps == null) return;
            _steps.PlayOneShot(bank[_stepIndex % bank.Length]);
            _stepIndex++;
        }
    }
}
