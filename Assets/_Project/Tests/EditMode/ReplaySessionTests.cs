using Chhalawa.AI;
using NUnit.Framework;

namespace Chhalawa.Tests
{
    public class ReplaySessionTests
    {
        static ReplaySession Session(params string[] heard) => new ReplaySession(heard);

        [Test]
        public void AnsweredQuestion_ReturnsAnswered()
        {
            var s = Session("SAFE_TARA_SONG");
            Assert.AreEqual(ReplaySession.Outcome.Answered, s.Ask("SAFE_TARA_SONG"));
            Assert.AreEqual(0, s.UnanswerableInARow);
        }

        [Test]
        public void UnheardQuestion_ReturnsSilentAndRaisesTemperature()
        {
            var s = Session("SAFE_TARA_SONG");
            Assert.AreEqual(ReplaySession.Outcome.Silent, s.Ask("TRAP_WHAT_AM_I_WEARING"));
            Assert.AreEqual(2f, s.TemperatureRise, 0.001f);
            Assert.AreEqual(4f, s.WarmthPenalty, 0.001f);
        }

        [Test]
        public void ThreeUnanswerableQuestions_Withdraws()
        {
            var s = Session();
            s.Ask("Q1"); s.Ask("Q2");
            Assert.IsFalse(s.HasWithdrawn);
            s.Ask("Q3");
            Assert.IsTrue(s.HasWithdrawn);
            Assert.IsTrue(s.IsOver);
        }

        [Test]
        public void AskingTheSameQuestionTwice_DoesNotConsumeATurn()
        {
            var s = Session("SAFE_TARA_SONG");
            s.Ask("SAFE_TARA_SONG");
            Assert.AreEqual(ReplaySession.Outcome.AlreadyAsked, s.Ask("SAFE_TARA_SONG"));
            Assert.AreEqual(2, s.QuestionsLeft);
        }

        [Test]
        public void TrapQuestionItCanAnswer_LearnsThePlayerVoice()
        {
            var s = Session("TRAP_WHAT_DAY");
            Assert.AreEqual(ReplaySession.Outcome.Answered, s.Ask("TRAP_WHAT_DAY"));
            Assert.IsTrue(s.PlayerVoiceLearned);
            Assert.AreEqual(4f, s.WarmthPenalty, 0.001f);
        }

        [Test]
        public void ThreeQuestions_AreTheLimit()
        {
            var s = Session("A", "B", "C");
            s.Ask("A"); s.Ask("B"); s.Ask("C");
            Assert.AreEqual(ReplaySession.Outcome.SessionOver, s.Ask("D"));
        }
    }
}
