using System.Collections;
using UnityEngine;

namespace Chhalawa.Interaction
{
    /// <summary>
    /// Physically constrained hinge with a latch and an analog peek (GDD 6).
    /// The Obri door uses the same script: the latch is what the story turns on.
    /// </summary>
    public class DoorInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform _hinge;
        [SerializeField] float _openAngle = 95f;
        [SerializeField] float _peekAngle = 14f;
        [SerializeField] float _openSeconds = 0.9f;
        [SerializeField] bool _latched;
        [SerializeField] AudioSource _audio;
        [SerializeField] AudioClip _latchOpen;
        [SerializeField] AudioClip _creak;

        bool _isOpen;
        bool _busy;
        float _angle;

        public string Prompt => _latched ? "Latch kholo" : (_isOpen ? "Band karo" : "Kholo");
        public bool CanInteract => !_busy;
        public bool IsLatched => _latched;

        public void SetLatched(bool value) => _latched = value;

        public void Interact(float speedMultiplier)
        {
            if (_busy) return;

            if (_latched)
            {
                _latched = false;
                if (_audio != null && _latchOpen != null) _audio.PlayOneShot(_latchOpen);
                return;
            }

            StartCoroutine(Swing(_isOpen ? 0f : _openAngle, Mathf.Max(0.25f, _openSeconds / Mathf.Max(0.5f, speedMultiplier))));
        }

        public void Peek() => StartCoroutine(Swing(_peekAngle, 0.4f));

        IEnumerator Swing(float target, float seconds)
        {
            _busy = true;
            if (_audio != null && _creak != null) _audio.PlayOneShot(_creak);

            float start = _angle;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.05f, seconds);
                _angle = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t));
                if (_hinge != null) _hinge.localRotation = Quaternion.Euler(0f, _angle, 0f);
                yield return null;
            }

            _angle = target;
            _isOpen = Mathf.Abs(target) > 40f;
            _busy = false;
        }
    }
}
