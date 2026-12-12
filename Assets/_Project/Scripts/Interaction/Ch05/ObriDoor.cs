using System;
using System.Collections;
using Chhalawa.Core;
using Chhalawa.Save;
using UnityEngine;

namespace Chhalawa.Interaction.Ch05
{
    /// <summary>
    /// The door the whole game is about. It does not open with a handle: the latch is frozen
    /// and has to be broken, and the save file records that it was (GDD 7.5).
    /// </summary>
    public class ObriDoor : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform _latch;
        [SerializeField] Transform _hinge;
        [SerializeField] AudioSource _audio;
        [SerializeField] AudioClip _latchScream;
        [SerializeField] AudioClip _creak;
        [SerializeField] float _breakSeconds = 4f;
        [SerializeField] float _openAngle = 100f;

        bool _broken;
        bool _open;
        float _progress;

        public string Prompt => _broken ? (_open ? "Khula hai" : "Darwaza kholo") : "Latch todo";
        public bool CanInteract => !_open;
        public float BreakProgress => _progress;
        public bool IsBroken => _broken;

        public event Action Broken;
        public event Action Opened;

        public void Interact(float speedMultiplier)
        {
            if (!_broken) StartCoroutine(BreakLatch(speedMultiplier));
            else if (!_open) StartCoroutine(Open());
        }

        IEnumerator BreakLatch(float speedMultiplier)
        {
            float speed = Mathf.Max(0.5f, speedMultiplier);
            while (_progress < 1f)
            {
                _progress += Time.deltaTime / (_breakSeconds / speed);
                yield return null;
            }

            _broken = true;
            if (_audio != null && _latchScream != null) _audio.PlayOneShot(_latchScream);
            if (_latch != null) _latch.localRotation = Quaternion.Euler(0f, 0f, 38f);

            Broken?.Invoke();
        }

        IEnumerator Open()
        {
            if (_audio != null && _creak != null) _audio.PlayOneShot(_creak);

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 1.4f;
                if (_hinge != null) _hinge.localRotation = Quaternion.Euler(0f, Mathf.SmoothStep(0f, _openAngle, t), 0f);
                yield return null;
            }

            _open = true;
            Record();
            Opened?.Invoke();
        }

        void Record()
        {
            if (!ServiceLocator.TryGet<SaveSystem>(out var save)) return;
            if (save.Current == null) save.SetCurrent(new SaveData());
            save.Current.ObriOpened = true;

            if (!save.Current.EvidenceIds.Contains(ChapterFlags.EvPhoneLog))
                save.Current.EvidenceIds.Add(ChapterFlags.EvPhoneLog);
        }
    }
}
