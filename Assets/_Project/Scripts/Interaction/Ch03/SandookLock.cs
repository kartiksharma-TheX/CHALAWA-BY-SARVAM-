using System;
using Chhalawa.Core;
using Chhalawa.Save;
using UnityEngine;

namespace Chhalawa.Interaction.Ch03
{
    /// <summary>
    /// One lock, three modes: digit, word, or an ordered placement sequence.
    /// Used by the three sandook puzzles in Chapter 3 (GDD 7.3).
    /// </summary>
    public class SandookLock : MonoBehaviour, IInteractable
    {
        public enum Mode { Digits, Word, Sequence }

        [SerializeField] Mode _mode = Mode.Digits;
        [SerializeField] string _solution = "0140";
        [SerializeField] string[] _sequence = { "bell", "thread", "coin", "key" };
        [SerializeField] string _puzzleId = "SANDOOK_DADI";
        [SerializeField] string _evidenceOnOpen = "EV_PHONE_LOG";
        [SerializeField] Transform _lid;
        [SerializeField] AudioSource _audio;
        [SerializeField] AudioClip _unlock;

        readonly System.Collections.Generic.List<string> _entered = new System.Collections.Generic.List<string>();
        bool _open;

        public bool IsOpen => _open;
        public string Prompt => _open ? "Khula hai" : "Taala kholo";
        public bool CanInteract => !_open;

        public event Action<string> Unlocked;
        public event Action<string> Failed;

        public void Interact(float speedMultiplier) { }

        /// <summary>UI calls this with one digit, one letter, or one item id.</summary>
        public void Enter(string token)
        {
            if (_open || string.IsNullOrEmpty(token)) return;

            if (_mode == Mode.Sequence)
            {
                _entered.Add(token);
                if (_entered.Count < _sequence.Length) return;
                Check(string.Join("|", _entered), string.Join("|", _sequence));
            }
            else
            {
                _entered.Add(token);
                string typed = string.Concat(_entered);

                if (typed.Length < _solution.Length) return;
                Check(typed, _solution);
            }
        }

        public void Clear() => _entered.Clear();

        void Check(string typed, string expected)
        {
            if (string.Equals(typed, expected, StringComparison.OrdinalIgnoreCase))
            {
                _open = true;
                if (_audio != null && _unlock != null) _audio.PlayOneShot(_unlock);
                if (_lid != null) _lid.localRotation = Quaternion.Euler(-70f, 0f, 0f);

                Record();
                Unlocked?.Invoke(_puzzleId);
            }
            else
            {
                _entered.Clear();
                Failed?.Invoke(_puzzleId);
            }
        }

        void Record()
        {
            if (!ServiceLocator.TryGet<SaveSystem>(out var save)) return;
            if (save.Current == null) save.SetCurrent(new SaveData());

            if (!string.IsNullOrEmpty(_evidenceOnOpen) && !save.Current.EvidenceIds.Contains(_evidenceOnOpen))
                save.Current.EvidenceIds.Add(_evidenceOnOpen);

            string flag = "PUZZLE_" + _puzzleId;
            if (!save.Current.CompletedSideInvestigationIds.Contains(flag))
                save.Current.CompletedSideInvestigationIds.Add(flag);
        }
    }
}
