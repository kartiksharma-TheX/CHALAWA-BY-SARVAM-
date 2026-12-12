using System;
using Chhalawa.Core;
using Chhalawa.Save;
using UnityEngine;

namespace Chhalawa.Interaction.Ch01
{
    /// <summary>Opening beat of Part 1: the bus door will not close, and the road is gone.</summary>
    public class BusDoorInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] Animator _doorAnimator;
        [SerializeField] string _openTrigger = "Open";
        [SerializeField] AudioSource _audio;
        [SerializeField] AudioClip _hiss;
        [SerializeField] DialogueRunnerRef _onOpened;

        bool _opened;

        public string Prompt => _opened ? "Darwaza khula hai" : "Darwaza kholo";
        public bool CanInteract => !_opened;
        public bool Opened => _opened;

        public event Action BusOpened;

        public void Interact(float speedMultiplier)
        {
            if (_opened) return;
            _opened = true;

            if (_doorAnimator != null && !string.IsNullOrEmpty(_openTrigger))
                _doorAnimator.SetTrigger(_openTrigger);
            if (_audio != null && _hiss != null) _audio.PlayOneShot(_hiss);

            RecordFlag();
            _onOpened?.Play();
            BusOpened?.Invoke();
        }

        static void RecordFlag()
        {
            if (!ServiceLocator.TryGet<SaveSystem>(out var save)) return;
            if (save.Current == null) save.SetCurrent(new SaveData());
            if (!save.Current.EvidenceIds.Contains(ChapterFlags.Ch01BusOpened))
                save.Current.EvidenceIds.Add(ChapterFlags.Ch01BusOpened);
        }
    }

    /// <summary>Optional dialogue hook, so the interaction assembly never hard-depends on a scene object.</summary>
    [Serializable]
    public class DialogueRunnerRef
    {
        [SerializeField] MonoBehaviour _runner;
        [SerializeField] string _sequenceId;

        public void Play()
        {
            if (_runner == null) return;
            var method = _runner.GetType().GetMethod("PlayById");
            if (method != null) method.Invoke(_runner, new object[] { _sequenceId });
        }
    }
}
