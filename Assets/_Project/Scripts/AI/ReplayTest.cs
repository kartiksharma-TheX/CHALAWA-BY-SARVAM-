using System;
using Chhalawa.Core;
using Chhalawa.Platform;
using UnityEngine;

namespace Chhalawa.AI
{
    /// <summary>
    /// Scene wrapper around ReplaySession. The player asks up to three questions at a door;
    /// the entity answers in 1.2 s if it has a recording, or goes silent for 4 s (GDD 5.1).
    /// </summary>
    public class ReplayTest : MonoBehaviour
    {
        [SerializeField] EntityVoiceLibrary _library;
        [SerializeField] string _placeId = "Ch02_Courtyard";
        [SerializeField] AudioSource _voiceSource;
        [SerializeField] WarmthSystem _warmth;

        ReplaySession _session;

        public event Action<string> Answered;     // question id
        public event Action<string> WentSilent;   // question id
        public event Action Withdrew;

        public bool IsActive { get; private set; }
        public int QuestionsLeft => _session?.QuestionsLeft ?? 0;

        void Awake()
        {
            var heard = _library != null
                ? _library.AnswerableQuestionIds(_placeId)
                : Array.Empty<string>();
            _session = new ReplaySession(heard);
        }

        public void Begin() => IsActive = true;
        public void End() => IsActive = false;

        public ReplaySession.Outcome Ask(string questionId)
        {
            if (!IsActive || _session == null) return ReplaySession.Outcome.SessionOver;

            var outcome = _session.Ask(questionId);
            Apply(outcome, questionId);
            return outcome;
        }

        void Apply(ReplaySession.Outcome outcome, string questionId)
        {
            switch (outcome)
            {
                case ReplaySession.Outcome.Answered:
                    var clip = _library != null ? _library.ClipFor(questionId) : null;
                    if (_voiceSource != null && clip != null) _voiceSource.PlayOneShot(clip);
                    Answered?.Invoke(questionId);
                    break;

                case ReplaySession.Outcome.Silent:
                    if (_warmth != null) _warmth.SetWarmth(_warmth.Warmth - ReplaySession.WarmthPenaltyPerWrong);
                    WentSilent?.Invoke(questionId);
                    if (_session.HasWithdrawn)
                    {
                        IsActive = false;
                        Withdrew?.Invoke();
                    }
                    break;
            }
        }

        public bool EntityKnowsPlayerVoice => _session != null && _session.PlayerVoiceLearned;
    }
}
