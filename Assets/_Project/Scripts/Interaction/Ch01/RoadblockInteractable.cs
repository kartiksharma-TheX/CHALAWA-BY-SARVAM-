using Chhalawa.Core;
using Chhalawa.Save;
using UnityEngine;

namespace Chhalawa.Interaction.Ch01
{
    /// <summary>Inspect the landslide: warm rock and cut pine tell the player the road is new.</summary>
    public class RoadblockInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] AudioSource _audio;
        [SerializeField] AudioClip _rockSlide;
        [SerializeField] string _inspectText = "Taza patthar. Abhi gira hai.";

        bool _inspected;

        public string Prompt => _inspected ? _inspectText : "Malba dekho";
        public bool CanInteract => true;

        public void Interact(float speedMultiplier)
        {
            if (!_inspected)
            {
                _inspected = true;
                if (_audio != null && _rockSlide != null) _audio.PlayOneShot(_rockSlide);
                AddEvidence(ChapterFlags.Ch01RoadblockInspected);
            }
        }

        static void AddEvidence(string id)
        {
            if (!ServiceLocator.TryGet<SaveSystem>(out var save)) return;
            if (save.Current == null) save.SetCurrent(new SaveData());
            if (!save.Current.EvidenceIds.Contains(id)) save.Current.EvidenceIds.Add(id);
        }
    }
}
