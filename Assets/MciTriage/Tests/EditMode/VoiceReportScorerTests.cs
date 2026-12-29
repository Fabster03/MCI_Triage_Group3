using MciTriage.Core;
using NUnit.Framework;

namespace MciTriage.Tests
{
    public class VoiceReportScorerTests
    {
        // P03: respiratory rate 36, pulse present, follows commands -> red
        private static VoiceContext Red(bool airwayOpened = false) => Context(3, TestPatients.Findings(rr: 36), airwayOpened);

        private static VoiceContext Context(int number, PatientFindings f, bool airwayOpened = false) => new VoiceContext
        {
            PatientNumber = number, Findings = f, AirwayOpened = airwayOpened, Reference = StartTriageEngine.Classify(f).Category,
        };

        private static VoiceScore Say(VoiceContext context, params string[] utterances)
        {
            var scorer = new VoiceReportScorer();
            foreach (var u in utterances) scorer.Add(u, RuleBasedExtractor.Extract(u), context);
            return scorer.Score;
        }

        [Test]
        public void CompleteCorrectReport_ScoresTen() =>
            Assert.AreEqual(10, Say(Red(), "Patient 3 is red, breathing over 30 per minute, pulse is present. Send an ambulance.").Total);

        [Test]
        public void SeveralUtterances_AddUp() =>
            Assert.AreEqual(10, Say(Red(), "This is patient three.", "He is awake.", "He has a radial pulse.", "Tag him red.", "I need a stretcher.").Total);

        [Test]
        public void WrongStatements_ScoreNothing() =>
            Assert.AreEqual(0, Say(Red(), "Patient 2 is green, not breathing, no pulse.").Total);

        [Test]
        public void SameFindingTwice_CountsOnce() =>
            Assert.AreEqual(1, Say(Red(), "He is awake.", "He is responsive.").Findings);

        [Test]
        public void LatestStatementCounts()
        {
            Assert.AreEqual(0, Say(Red(), "He is awake.", "He is unconscious.").Findings);
            Assert.AreEqual(1, Say(Red(), "He is unconscious.", "He is awake.").Findings);
        }

        [Test]
        public void UnclearStatement_ScoresNothing() => Assert.AreEqual(0, Say(Red(), "Maybe he is breathing.").Total);

        [TestCase("Respiratory rate is 36.", 1)]
        [TestCase("Respiratory rate is over 30.", 1)]
        [TestCase("Respiratory rate is 34.", 0)]
        [TestCase("Respiratory rate is under 30.", 0)]
        public void RespiratoryRate_ExactOrCorrectSideOf30(string said, int findings) =>
            Assert.AreEqual(findings, Say(Red(), said).Findings);

        [Test]
        public void ExactlyThirty_IsNotOver30()
        {
            var c = Context(1, TestPatients.Findings(rr: 30));
            Assert.AreEqual(0, Say(c, "Respiratory rate is over 30.").Findings);
            Assert.AreEqual(1, Say(c, "Respiratory rate is under 30.").Findings);
        }

        [Test]
        public void BreathingAfterAirway_NeedsTheIntervention()
        {
            var f = TestPatients.Findings(breathing: false, afterAirway: true, rr: 8);
            const string said = "After opening the airway she is breathing.";
            Assert.AreEqual(0, Say(Context(4, f), said).Findings);
            Assert.AreEqual(1, Say(Context(4, f, airwayOpened: true), said).Findings);
        }

        [Test]
        public void FillerWords_DoNotTriggerRepetitionLock()
        {
            Assert.IsFalse(VoiceReportScorer.IsRepetitive("the man the pulse the airway"));
            Assert.IsTrue(VoiceReportScorer.IsRepetitive("red red red"));
        }

        [Test]
        public void Brevity_UsesLongestUtterance()
        {
            const string padding = "a b c d e f g h i j k l m n o p ";
            Assert.AreEqual(1, Say(Red(), "He is awake.", padding + "he is awake.").Brevity);
            Assert.AreEqual(0, Say(Red(), padding + padding + "he is awake.").Brevity);
        }
    }
}
