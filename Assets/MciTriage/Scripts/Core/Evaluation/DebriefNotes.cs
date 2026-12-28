using System.Collections.Generic;
using System.Linq;

namespace MciTriage.Core
{
    /// <summary>
    /// Short learning points for the debriefing, most important first:
    /// critical under-triage, missed re-triage, untagged patients, other wrong tags,
    /// skipped START steps, unnecessary assessments. If nothing went wrong, one positive note.
    /// </summary>
    public static class DebriefNotes
    {
        public static List<string> Build(SessionReport report, int max = 4)
        {
            var notes = new List<string>();
            var patients = report.Patients;

            foreach (var p in patients.Where(p => p.CriticalUnderTriage))
                notes.Add($"{p.PatientId} needed RED but was tagged {Name(p.Assigned)}: {Reason(p)}");

            foreach (var p in patients.Where(p => p.OutdatedAtEnd))
                notes.Add($"{p.PatientId} got worse after tagging (now {Name(p.ReferenceAtEnd.Category)}). Re-check tagged patients.");

            var untagged = patients.Where(p => p.Outcome == TriageOutcome.NotTriaged).Select(p => p.PatientId).ToList();
            if (untagged.Count > 0)
                notes.Add($"Not tagged: {string.Join(", ", untagged)}. Every patient needs a tag.");

            foreach (var p in patients.Where(p => !p.CriticalUnderTriage &&
                                                  (p.Outcome == TriageOutcome.UnderTriage || p.Outcome == TriageOutcome.OverTriage)))
                notes.Add($"{p.PatientId} should be {Name(p.ReferenceAtDecision.Category)}, not {Name(p.Assigned)}: {Reason(p)}");

            var skipped = patients.Where(p => p.Outcome != TriageOutcome.NotTriaged && p.MissingSteps.Count > 0).ToList();
            if (skipped.Count > 0)
                notes.Add("START steps skipped before tagging: " +
                          string.Join("; ", skipped.Select(p => $"{p.PatientId} ({string.Join(", ", p.MissingSteps.Select(Step))})")));

            int unnecessary = patients.Sum(p => p.UnnecessaryAssessmentCount);
            if (unnecessary > 0)
                notes.Add($"{unnecessary} assessment(s) were not needed for START (e.g. heart rate, SpO2, repeats). They cost time.");

            if (notes.Count == 0)
                notes.Add("All patients tagged correctly, following every START step. Well done!");

            return notes.Take(max).ToList();
        }

        public static string Step(StartStep step)
        {
            switch (step)
            {
                case StartStep.Ambulation: return "walking";
                case StartStep.Breathing: return "breathing";
                case StartStep.AirwayRepositioning: return "open airway";
                case StartStep.RespiratoryRate: return "resp. rate";
                case StartStep.Perfusion: return "pulse / cap. refill";
                case StartStep.MentalStatus: return "commands";
                default: return step.ToString();
            }
        }

        private static string Name(TriageCategory c) => c.ColorName().ToUpperInvariant();

        private static string Reason(PatientResult p) => p.ReferenceAtDecision.Rationale.TrimEnd('.') + ".";
    }
}
