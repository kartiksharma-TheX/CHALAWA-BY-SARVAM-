using System;
using Chhalawa.Narrative;
using UnityEngine;

namespace Chhalawa.Interaction.Ch03
{
    /// <summary>
    /// Baba Narsingh at the gate. He will not cross it, and he tells the truth in one line:
    /// his name is on the seal, but the family closed the door (GDD 3, 7.3).
    /// </summary>
    public class TantrikEncounter : MonoBehaviour, IInteractable
    {
        [SerializeField] DialogueRunner _runner;
        [SerializeField] DialogueDatabase _firstMeeting;
        [SerializeField] DialogueDatabase _secondMeeting;
        [SerializeField] AudioSource _bell;

        int _talks;

        public string Prompt => _talks == 0 ? "Baaba se baat karo" : "Phir se poochho";
        public bool CanInteract => _talks < 2;

        public event Action<int> Talked;

        public void Interact(float speedMultiplier)
        {
            if (_talks >= 2) return;

            if (_bell != null) _bell.Play();
            if (_runner != null) _runner.Play(_talks == 0 ? _firstMeeting : _secondMeeting);

            _talks++;
            Talked?.Invoke(_talks);
        }
    }
}
