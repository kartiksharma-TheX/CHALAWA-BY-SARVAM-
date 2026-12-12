using Chhalawa.Core;
using Chhalawa.Save;
using UnityEngine;

namespace Chhalawa.Interaction.Ch01
{
    /// <summary>Bhim Chacha hands over the pocket radio: the game's second verb and its folklore layer.</summary>
    public class RadioPickupInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] AudioSource _audio;
        [SerializeField] AudioClip _staticClip;
        [SerializeField] GameObject _radioProp;

        bool _taken;

        public string Prompt => "Radio lo";
        public bool CanInteract => !_taken;

        public void Interact(float speedMultiplier)
        {
            if (_taken) return;
            _taken = true;

            if (_audio != null && _staticClip != null) _audio.PlayOneShot(_staticClip);
            if (_radioProp != null) _radioProp.SetActive(false);

            if (ServiceLocator.TryGet<SaveSystem>(out var save))
            {
                if (save.Current == null) save.SetCurrent(new SaveData());
                save.Current.RadioBattery = 3;
                if (!save.Current.EvidenceIds.Contains(ChapterFlags.Ch01RadioTaken))
                    save.Current.EvidenceIds.Add(ChapterFlags.Ch01RadioTaken);
            }
        }
    }
}
