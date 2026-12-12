using System;
using UnityEngine;

namespace Chhalawa.Core
{
    /// <summary>Warmth per GDD 6 and 9. Drain rates are per difficulty; fire restores at a fixed rate.</summary>
    public class WarmthSystem : MonoBehaviour
    {
        public const float MaxWarmth = 100f;
        public const float FireRecoveryPerSecond = 6f;

        [SerializeField] float _warmth = 72f;
        [SerializeField] bool _sheltered;
        [SerializeField] bool _nearFire;
        [SerializeField] bool _blizzard;

        public float Warmth => _warmth;
        public bool HandsShaking => _warmth < 30f;

        /// <summary>Cold slows interaction to half speed (GDD 6: failure, never death).</summary>
        public float InteractionSpeedMultiplier => HandsShaking ? 0.5f : 1f;

        public event Action<float> WarmthChanged;

        public static float DrainPerSecond(Difficulty d) => d switch
        {
            Difficulty.Story => 0.8f,
            Difficulty.Radionoise => 1.6f,
            _ => 1.2f
        };

        public void SetSheltered(bool value) => _sheltered = value;
        public void SetNearFire(bool value) => _nearFire = value;
        public void SetBlizzard(bool value) => _blizzard = value;

        void Update()
        {
            var settings = ServiceLocator.TryGet<GameSettings>(out var s) ? s : GameSettings.Defaults();
            float delta;

            if (_nearFire)
            {
                delta = FireRecoveryPerSecond;
            }
            else
            {
                delta = -DrainPerSecond(settings.Difficulty);
                if (_sheltered) delta *= 0.4f;
                if (_blizzard) delta *= 1.5f;
            }

            SetWarmth(_warmth + delta * Time.deltaTime);
        }

        public void SetWarmth(float value)
        {
            float next = Mathf.Clamp(value, 0f, MaxWarmth);
            if (Mathf.Approximately(next, _warmth)) return;
            _warmth = next;
            WarmthChanged?.Invoke(_warmth);
        }
    }
}
