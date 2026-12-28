using System.Collections.Generic;
using MciTriage.Core;
using NUnit.Framework;

namespace MciTriage.Tests
{
    public class DebriefNotesTests
    {
        static StartDecision Ref(TriageCategory c, string why = "Reason.") =>
            new StartDecision(c, new List<StartStep> { StartStep.Ambulation, StartStep.Breathing }, why);

        static PatientResult Result(string id, TriageCategory assigned, TriageCategory reference, TriageOutcome outcome)
        {
            var r = Ref(reference, "Respiratory rate > 30/min.");
            return new PatientResult { PatientId = id, Assigned = assigned, Outcome = outcome, ReferenceAtDecision = r, ReferenceAtEnd = r };
        }

        static SessionReport Report(params PatientResult[] patients)
        {
            var report = new SessionReport();
            report.Patients.AddRange(patients);
            return report;
        }

        [Test]
        public void PerfectRun_GivesOnePositiveNote()
        {
            var notes = DebriefNotes.Build(Report(Result("P01", TriageCategory.Minor, TriageCategory.Minor, TriageOutcome.Correct)));
            Assert.AreEqual(1, notes.Count);
            StringAssert.Contains("Well done", notes[0]);
        }

        [Test]
        public void CriticalUnderTriage_ComesFirst_WithTheReason()
        {
            var critical = Result("P03", TriageCategory.Delayed, TriageCategory.Immediate, TriageOutcome.UnderTriage);
            critical.CriticalUnderTriage = true;
            var notes = DebriefNotes.Build(Report(
                Result("P05", TriageCategory.None, TriageCategory.Expectant, TriageOutcome.NotTriaged),
                critical));

            StringAssert.StartsWith("P03 needed RED but was tagged YELLOW", notes[0]);
            StringAssert.Contains("Respiratory rate > 30/min.", notes[0]);
            StringAssert.Contains("Not tagged: P05", notes[1]);
        }

        [Test]
        public void MissedRetriage_AndSkippedSteps_AndUnnecessaryAssessments_AreReported()
        {
            var worse = Result("P02", TriageCategory.Delayed, TriageCategory.Delayed, TriageOutcome.Correct);
            worse.OutdatedAtEnd = true;
            worse.ReferenceAtEnd = Ref(TriageCategory.Immediate);
            worse.MissingSteps.Add(StartStep.Perfusion);
            worse.UnnecessaryAssessmentCount = 2;

            var notes = DebriefNotes.Build(Report(worse));
            Assert.AreEqual(3, notes.Count);
            StringAssert.Contains("P02 got worse after tagging (now RED)", notes[0]);
            StringAssert.Contains("P02 (pulse / cap. refill)", notes[1]);
            StringAssert.StartsWith("2 assessment(s)", notes[2]);
        }

        [Test]
        public void Notes_AreLimited()
        {
            var patients = new List<PatientResult>();
            for (int i = 1; i <= 6; i++)
            {
                var p = Result("P0" + i, TriageCategory.Delayed, TriageCategory.Immediate, TriageOutcome.UnderTriage);
                p.CriticalUnderTriage = true;
                patients.Add(p);
            }
            Assert.AreEqual(4, DebriefNotes.Build(Report(patients.ToArray())).Count);
        }
    }
}
