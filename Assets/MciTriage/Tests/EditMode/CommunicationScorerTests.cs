using MciTriage.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MciTriage.Tests
{
    public class CommunicationScorerTests
    {
        GameObject go;
        CommunicationScorer scorer;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("Scorer");
            scorer = go.AddComponent<CommunicationScorer>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(go);

        [Test]
        public void CompleteShortReport_ScoresTen()
        {
            var r = scorer.Evaluate("P03 red, not breathing after airway opened, no pulse. Need stretcher.", 5f);
            Assert.AreEqual(10, r.total, r.ToString());
            Assert.IsFalse(r.gamingDetected);
        }

        [Test]
        public void EmptyMessage_ScoresZero()
        {
            var r = scorer.Evaluate("   ", 1f);
            Assert.AreEqual(0, r.total);
            StringAssert.Contains("Empty", r.feedback);
        }

        [Test]
        public void KeywordsMatchWholeWordsOnly()
        {
            // "required" must not count as "red", "patients" not as a patient ID
            var r = scorer.Evaluate("more patients required here", 1f);
            Assert.AreEqual(0, r.patientIdScore);
            Assert.AreEqual(0, r.triageCategoryScore);
            Assert.AreEqual(0, r.actionRequestScore);
        }

        [Test]
        public void OverlappingFindings_CountedOnce()
        {
            var r = scorer.Evaluate("not breathing", 1f);
            Assert.AreEqual(1, r.clinicalFindingScore);

            r = scorer.Evaluate("unconscious", 1f);
            Assert.AreEqual(1, r.clinicalFindingScore);
        }

        [Test]
        public void TwoDistinctFindings_ScoreTwo()
        {
            var r = scorer.Evaluate("chest bleeding pulse", 1f);
            Assert.AreEqual(2, r.clinicalFindingScore);
        }

        [Test]
        public void PunctuationDoesNotBreakMatching()
        {
            var r = scorer.Evaluate("Patient 2: YELLOW!", 1f);
            Assert.AreEqual(2, r.patientIdScore);
            Assert.AreEqual(2, r.triageCategoryScore);
        }

        [Test]
        public void RepeatedWords_DetectedAsGaming()
        {
            var r = scorer.Evaluate("red red red P01 need", 1f);
            Assert.IsTrue(r.gamingDetected);
            Assert.AreEqual(0, r.total);
        }

        [TestCase(15, 2)]
        [TestCase(16, 1)]
        [TestCase(30, 1)]
        [TestCase(31, 0)]
        public void Brevity_DependsOnWordCount(int words, int expected)
        {
            var msg = string.Join(" ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, words), i => "w" + i));
            var r = scorer.Evaluate(msg, 1f);
            Assert.AreEqual(words, r.wordCount);
            Assert.AreEqual(expected, r.brevityScore);
        }
    }
}
