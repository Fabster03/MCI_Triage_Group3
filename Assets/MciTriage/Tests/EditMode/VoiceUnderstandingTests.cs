using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using MciTriage.Core;
using MciTriage.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace MciTriage.Tests
{
    /// <summary>
    /// Understanding of spoken findings: offline rules, and recorded answers of the language model
    /// (VoiceModelAnswers.json) so the tests need no running server.
    /// </summary>
    public class VoiceUnderstandingTests
    {
        [Serializable] public class Case { public string split; public string sentence; public string[] expected; public string[] unclear; public string answer; public float seconds; }
        [Serializable] public class CaseFile { public string model; public Case[] cases; }
        [Serializable] private class Msg { public string content; }
        [Serializable] private class Chat { public Msg message; }

        private static CaseFile Load([CallerFilePath] string here = "") =>
            JsonUtility.FromJson<CaseFile>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(here), "VoiceModelAnswers.json")));

        private static string AsResponse(string answer) => JsonUtility.ToJson(new Chat { message = new Msg { content = answer } });

        /// <summary>Facts that were never said. Breathing may be concluded from a rate or the airway check.</summary>
        private static List<string> Wrong(Case c, VoiceExtraction got) => got.Facts.Select(f => f.ToString())
            .Where(f => !c.expected.Contains(f) &&
                        !(f == "breathing=yes" && c.expected.Any(e => e.StartsWith("respiratory_rate") || e == "breathing_after_airway=yes")) &&
                        !(f == "breathing=no" && c.expected.Contains("breathing_after_airway=no"))).ToList();

        private static List<string> Missing(Case c, VoiceExtraction got) =>
            c.expected.Where(e => got.Facts.All(f => f.ToString() != e)).ToList();

        private static (int right, int wrong, int missing, int total) Measure(IEnumerable<Case> cases, Func<Case, VoiceExtraction> run, string label)
        {
            int right = 0, wrong = 0, missing = 0, total = 0;
            foreach (var c in cases)
            {
                var got = run(c);
                var w = Wrong(c, got);
                var m = Missing(c, got);
                total++; wrong += w.Count; missing += m.Count;
                if (w.Count + m.Count == 0) right++;
                else Debug.Log($"[VOICE] {label} \"{c.sentence}\" wrong: {string.Join(", ", w)} missing: {string.Join(", ", m)} ambiguous: {string.Join(", ", got.Ambiguous)} rejected: {string.Join("; ", got.Rejected)}");
            }
            Debug.Log($"[VOICE] {label}: {right}/{total} sentences fully right, wrong facts {wrong}, missing facts {missing}");
            return (right, wrong, missing, total);
        }

        private static VoiceExtraction Rules(Case c) => RuleBasedExtractor.Extract(c.sentence);
        private static VoiceExtraction Model(Case c) => VoiceFactValidator.Merge(OllamaProtocol.ParseResponse(AsResponse(c.answer), c.sentence), Rules(c));

        // All sentences were written for these tests; real speech will be less tidy. The last argument is the
        // number of wrong facts that is known and accepted. Raise it only on purpose.
        // Known: "Patient 5 is dead" is read as "not conscious" by the model.
        // First run on "unseen" before any fix for it: model 25/28 with 1 wrong fact, rules alone 20/28 with 2.
        [TestCase("dev", 0)]
        [TestCase("test", 0)]
        [TestCase("fresh", 0)]
        [TestCase("final", 0)]
        [TestCase("unseen", 0)]
        public void OfflineRules_WrongFactsWithinLimit(string split, int limit)
        {
            var r = Measure(Load().cases.Where(c => c.split == split), Rules, "rules " + split);
            Assert.Greater(r.total, 0);
            Assert.LessOrEqual(r.wrong, limit);
        }

        [TestCase("dev", 24, 0)]
        [TestCase("test", 28, 1)]
        [TestCase("fresh", 25, 0)]
        [TestCase("final", 26, 0)]
        [TestCase("unseen", 25, 0)]
        public void ModelWithChecks_StaysAccurate(string split, int minimumRight, int limit)
        {
            var r = Measure(Load().cases.Where(c => c.split == split), Model, "model " + split);
            Assert.GreaterOrEqual(r.right, minimumRight);
            Assert.LessOrEqual(r.wrong, limit);
        }

        [Test]
        public void Quote_MustBeSaid()
        {
            var r = VoiceFactValidator.Validate("He answers my questions.", new[]
            {
                ("consciousness", "yes", "answers questions"), ("radial_pulse", "yes", "has a pulse"), ("score", "10", "answers"), ("triage", "blue", "answers"),
            }, new string[0]);
            Assert.AreEqual("yes", r.ValueOf(VoiceField.Consciousness));
            Assert.AreEqual(1, r.Facts.Count);
            Assert.AreEqual(3, r.Rejected.Count);
        }

        [Test]
        public void ModelAndRulesDisagree_AsksForRepeat()
        {
            const string said = "He is not breathing.";
            var model = VoiceFactValidator.Validate(said, new[] { ("breathing", "yes", "breathing") }, new string[0]);
            var merged = VoiceFactValidator.Merge(model, RuleBasedExtractor.Extract(said));
            Assert.IsTrue(merged.NeedsRepeat);
            Assert.AreEqual(0, merged.Facts.Count);
        }

        [TestCase("")]
        [TestCase("not json")]
        [TestCase("{\"message\":{\"content\":\"{}\"}}")]
        public void UnusableAnswer_Throws(string response) =>
            Assert.Throws<FormatException>(() => OllamaProtocol.ParseResponse(response, "He is breathing."));

        [Test]
        public void Request_EscapesTranscript() =>
            StringAssert.Contains("say \\\"hi\\\"", OllamaProtocol.BuildRequest("say \"hi\""));
    }
}
