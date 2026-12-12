using System.Collections;
using Chhalawa.Core;
using UnityEngine;

namespace Chhalawa.Interaction.Ch01
{
    /// <summary>Chai at the dhaba: the first warmth source in the game, and the first kindness.</summary>
    public class ChaiStationInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] AudioSource _audio;
        [SerializeField] AudioClip _pour;
        [SerializeField] WarmthSystem _warmth;
        [SerializeField] float _warmthRestore = 22f;
        [SerializeField] float _pourSeconds = 1.2f;

        bool _pouring;
        bool _served;

        public string Prompt => _served ? "Chai ho gayi" : "Chai lo";
        public bool CanInteract => !_pouring && !_served;

        public void Interact(float speedMultiplier) => StartCoroutine(Pour(speedMultiplier));

        IEnumerator Pour(float speedMultiplier)
        {
            _pouring = true;
            if (_audio != null && _pour != null) _audio.PlayOneShot(_pour);

            yield return new WaitForSeconds(_pourSeconds / Mathf.Max(0.5f, speedMultiplier));

            if (_warmth != null) _warmth.SetWarmth(_warmth.Warmth + _warmthRestore);
            _served = true;
            _pouring = false;
        }
    }
}
