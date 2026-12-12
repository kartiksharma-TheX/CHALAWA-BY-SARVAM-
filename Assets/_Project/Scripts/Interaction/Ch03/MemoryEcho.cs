using System.Collections;
using Chhalawa.Narrative;
using Chhalawa.World;
using UnityEngine;

namespace Chhalawa.Interaction.Ch03
{
    /// <summary>
    /// A 2021 memory played in place: Tara in the room with Aarav, so the ending lands on a
    /// person rather than a diary (GDD 2.4). Triggers the time shift behind the player.
    /// </summary>
    public class MemoryEcho : MonoBehaviour
    {
        [SerializeField] DialogueDatabase _sequence;
        [SerializeField] DialogueRunner _runner;
        [SerializeField] TimeShiftController _timeShift;
        [SerializeField] string _roomId = "Hall";
        [SerializeField] float _delayBefore = 1.5f;
        [SerializeField] bool _once = true;

        bool _played;

        void OnTriggerEnter(Collider other)
        {
            if (_played && _once) return;
            if (!other.CompareTag("Player")) return;
            Play();
        }

        public void Play()
        {
            if (_played && _once) return;
            _played = true;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            yield return new WaitForSeconds(_delayBefore);

            if (_timeShift != null && _timeShift.CanShift(_roomId))
                _timeShift.Shift(_roomId, true);

            if (_runner != null && _sequence != null)
                _runner.Play(_sequence);
        }
    }
}
