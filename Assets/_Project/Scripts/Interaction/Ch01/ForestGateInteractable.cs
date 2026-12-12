using Chhalawa.AI;
using Chhalawa.Core;
using UnityEngine;

namespace Chhalawa.Interaction.Ch01
{
    /// <summary>
    /// The forest gate is where the Replay Test is taught (GDD 26: core verb inside eight minutes).
    /// Opening the gate arms the encounter; the door itself does the asking.
    /// </summary>
    public class ForestGateInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] ReplayTest _encounter;
        [SerializeField] AudioSource _audio;
        [SerializeField] AudioClip _gateCreak;

        bool _armed;

        public string Prompt => _armed ? "Andar jao" : "Darwaza kholo";
        public bool CanInteract => !_armed;

        public void Interact(float speedMultiplier)
        {
            if (_armed) return;
            _armed = true;

            if (_audio != null && _gateCreak != null) _audio.PlayOneShot(_gateCreak);
            if (_encounter != null) _encounter.Begin();

            Debug.Log("[Ch01] Replay Test armed at the forest gate.");
        }
    }
}
