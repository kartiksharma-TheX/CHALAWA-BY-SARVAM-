using System;
using System.Collections.Generic;

namespace Chhalawa.AI
{
    /// <summary>
    /// The Replay Test as pure logic, so it can be unit-tested without a scene (GDD 5.1).
    /// Law 2: the entity cannot answer a question whose answer it never heard.
    /// </summary>
    public class ReplaySession
    {
        public const float AnswerDelay = 1.2f;
        public const float SilenceDelay = 4f;
        public const float WithdrawSeconds = 90f;
        public const float WarmthPenaltyPerWrong = 4f;
        public const float TemperatureRiseOnSilence = 2f;

        readonly HashSet<string> _heard;
        readonly HashSet<string> _asked = new HashSet<string>();

        public ReplaySession(IEnumerable<string> heardQuestionIds)
        {
            _heard = new HashSet<string>(heardQuestionIds ?? Array.Empty<string>());
        }

        public int QuestionsLeft { get; private set; } = 3;
        public int UnanswerableInARow { get; private set; }
        public bool HasWithdrawn { get; private set; }
        public bool PlayerVoiceLearned { get; private set; }
        public float WarmthPenalty { get; private set; }
        public float TemperatureRise { get; private set; }

        public bool IsOver => HasWithdrawn || QuestionsLeft <= 0;

        public enum Outcome { Answered, Silent, AlreadyAsked, SessionOver }

        /// <summary>true when the entity has a recording that answers this question.</summary>
        public bool CanAnswer(string questionId) =>
            !string.IsNullOrEmpty(questionId) && _heard.Contains(questionId);

        public Outcome Ask(string questionId)
        {
            if (IsOver) return Outcome.SessionOver;

            if (!string.IsNullOrEmpty(questionId) && !_asked.Add(questionId))
                return Outcome.AlreadyAsked;

            QuestionsLeft--;

            if (CanAnswer(questionId))
            {
                UnanswerableInARow = 0;

                // A trap question it can answer is a question the player handed over.
                if (!IsSafe(questionId))
                {
                    PlayerVoiceLearned = true;
                    WarmthPenalty += WarmthPenaltyPerWrong;
                }

                return Outcome.Answered;
            }

            UnanswerableInARow++;
            TemperatureRise += TemperatureRiseOnSilence;
            WarmthPenalty += WarmthPenaltyPerWrong;

            if (UnanswerableInARow >= 3)
                HasWithdrawn = true;

            return Outcome.Silent;
        }

        /// <summary>Authored safe questions teach the rule; trap questions cost the player.</summary>
        static bool IsSafe(string questionId) =>
            !string.IsNullOrEmpty(questionId) && questionId.StartsWith("SAFE_", StringComparison.Ordinal);

        public void Reset()
        {
            QuestionsLeft = 3;
            UnanswerableInARow = 0;
            HasWithdrawn = false;
            _asked.Clear();
        }
    }
}
