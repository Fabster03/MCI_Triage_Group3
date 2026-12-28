using System;
using System.Linq;
using MciTriage.Core;
using NUnit.Framework;

namespace MciTriage.Tests
{
    public class SessionSummaryCsvTests
    {
        static SessionReport Report()
        {
            var r = new SessionReport { ScenarioId = "tunnel_bus_crash", ParticipantId = "T07", EndReason = "Completed", TotalDurationSeconds = 123.4 };
            r.Patients.Add(new PatientResult { PatientId = "P01", Outcome = TriageOutcome.Correct, DecisionTimeSeconds = 10, AssessmentCount = 2 });
            r.Patients.Add(new PatientResult { PatientId = "P03", Outcome = TriageOutcome.UnderTriage, CriticalUnderTriage = true, DecisionTimeSeconds = 30, AssessmentCount = 4, UnnecessaryAssessmentCount = 1 });
            r.Patients.Add(new PatientResult { PatientId = "P05", Outcome = TriageOutcome.NotTriaged });
            r.TriageOrder.AddRange(new[] { "P01", "P03" });
            return r;
        }

        [Test]
        public void Row_HasOneCellPerHeaderColumn()
        {
            var row = SessionSummaryCsv.Row(Report(), "test", new DateTime(2026, 12, 28, 14, 5, 0));
            Assert.AreEqual(SessionSummaryCsv.Header.Split(',').Length, row.Split(',').Length);
        }

        [Test]
        public void Row_ContainsTheKeyValues()
        {
            var cells = SessionSummaryCsv.Row(Report(), "practice", new DateTime(2026, 12, 28, 14, 5, 0)).Split(',');
            var header = SessionSummaryCsv.Header.Split(',').ToList();
            string Cell(string name) => cells[header.IndexOf(name)];

            Assert.AreEqual("2026-12-28 14:05:00", Cell("timestamp"));
            Assert.AreEqual("T07", Cell("participant_id"));
            Assert.AreEqual("practice", Cell("run_type"));
            Assert.AreEqual("123.4", Cell("duration_s"));
            Assert.AreEqual("3", Cell("patients"));
            Assert.AreEqual("2", Cell("triaged"));
            Assert.AreEqual("1", Cell("critical_under_triage"));
            Assert.AreEqual("1", Cell("not_triaged"));
            Assert.AreEqual("0.333", Cell("accuracy"));
            Assert.AreEqual("20", Cell("mean_decision_time_s"));
            Assert.AreEqual("6", Cell("assessments"));
            Assert.AreEqual("1", Cell("unnecessary_assessments"));
            Assert.AreEqual("P01 > P03", Cell("triage_order"));
        }

        [TestCase("T01", "T01")]
        [TestCase(" t 01 ", "t01")]
        [TestCase("a,b;\"c\"", "abc")]
        [TestCase("P-03_x", "P-03_x")]
        [TestCase(null, "")]
        public void SanitizeId_KeepsOnlySafeCharacters(string input, string expected)
        {
            Assert.AreEqual(expected, SessionSummaryCsv.SanitizeId(input));
        }
    }
}
