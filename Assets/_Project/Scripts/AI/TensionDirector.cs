using System;
using UnityEngine;

namespace Chhalawa.AI
{
    public enum TensionBand { Calm = 0, Unease = 1, Pressure = 2, Hunt = 3 }

    /// <summary>
    /// A scorer, not a spawner (GDD 9). Reads five inputs, returns a band; the authored
    /// event table decides what may play. Seeded RNG so a bug report can be reproduced.
    /// </summary>
    public class TensionDirector : MonoBehaviour
    {
        [SerializeField] int _chapterIndex = 1;
        [SerializeField] int _seed = 1401;

        [Header("Inputs")]
        [SerializeField] float _secondsInDarkness;
        [SerializeField] int _loudEventsThisMinute;
        [SerializeField] float _flashlightOnSeconds;
        [SerializeField] int _stressProxies;

        float _score;
        float _lastTier3Time = -999f;

        public float Score => _score;
        public TensionBand Band => _score < 25f ? TensionBand.Calm
                                : _score < 50f ? TensionBand.Unease
                                : _score < 75f ? TensionBand.Pressure
                                : TensionBand.Hunt;

        public System.Random Rng { get; private set; }

        void Awake() => Rng = new System.Random(_seed);

        void Update()
        {
            float dt = Time.deltaTime;

            if (_secondsInDarkness > 20f) _score += 0.4f * dt;
            _score -= 1f * dt;                       // natural decay
            _score += _loudEventsThisMinute * 0.1f * dt;

            float floor = _chapterIndex >= 4 ? 35f : (_chapterIndex == 5 ? 20f : 0f);
            _score = Mathf.Clamp(_score, floor, 100f);
        }

        public void ReportLoudEvent()
        {
            _loudEventsThisMinute++;
            _score = Mathf.Min(100f, _score + 6f);
        }

        public void ReportWrongAnswer() => _score = Mathf.Min(100f, _score + 18f);
        public void ReportDarkness(float seconds) => _secondsInDarkness = seconds;
        public void ReportFlashlight(float seconds) => _flashlightOnSeconds = seconds;
        public void ReportStressProxy() => _stressProxies++;

        /// <summary>Tier 3 needs a 180 s gap; relief is forced for 120 s afterwards.</summary>
        public bool CanPlay(TensionBand tier)
        {
            if (tier == TensionBand.Hunt)
                return Time.time - _lastTier3Time >= 180f;
            if (tier == TensionBand.Pressure)
                return Time.time - _lastTier3Time >= 120f;
            return true;
        }

        public void NotifyPlayed(TensionBand tier)
        {
            if (tier == TensionBand.Hunt)
            {
                _lastTier3Time = Time.time;
                _score = Mathf.Max(0f, _score - 40f);
            }
        }
    }
}
