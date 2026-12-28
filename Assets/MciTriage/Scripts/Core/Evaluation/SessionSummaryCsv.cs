using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace MciTriage.Core
{
    /// <summary>
    /// One row per run for the user study: all participants end up in one table
    /// (<c>sessions_summary.csv</c>) that can be opened directly in Excel, R or Python.
    /// The per-event detail stays in the individual <c>_events.csv</c> files.
    /// </summary>
    public static class SessionSummaryCsv
    {
        public const string Header =
            "timestamp,participant_id,run_type,scenario_id,end_reason,duration_s," +
            "patients,triaged,correct,under_triage,over_triage,critical_under_triage,not_triaged," +
            "accuracy,under_triage_rate,over_triage_rate,protocol_adherence_rate," +
            "mean_decision_time_s,exceeded_target_time,assessments,unnecessary_assessments,outdated_at_end,triage_order";

        public static string Row(SessionReport report, string runType, DateTime timestamp)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            var ci = CultureInfo.InvariantCulture;
            string F(double v) => v.ToString("0.###", ci);

            var p = report.Patients;
            var cells = new[]
            {
                timestamp.ToString("yyyy-MM-dd HH:mm:ss", ci),
                report.ParticipantId ?? "",
                runType ?? "",
                report.ScenarioId ?? "",
                report.EndReason ?? "",
                F(report.TotalDurationSeconds),
                report.PatientCount.ToString(ci),
                report.TriagedCount.ToString(ci),
                report.CorrectCount.ToString(ci),
                report.UnderTriageCount.ToString(ci),
                report.OverTriageCount.ToString(ci),
                report.CriticalUnderTriageCount.ToString(ci),
                p.Count(x => x.Outcome == TriageOutcome.NotTriaged).ToString(ci),
                F(report.Accuracy),
                F(report.UnderTriageRate),
                F(report.OverTriageRate),
                F(report.ProtocolAdherenceRate),
                report.MeanDecisionTimeSeconds.HasValue ? F(report.MeanDecisionTimeSeconds.Value) : "",
                p.Count(x => x.ExceededTargetTime).ToString(ci),
                p.Sum(x => x.AssessmentCount).ToString(ci),
                p.Sum(x => x.UnnecessaryAssessmentCount).ToString(ci),
                p.Count(x => x.OutdatedAtEnd).ToString(ci),
                string.Join(" > ", report.TriageOrder),
            };
            return string.Join(",", cells.Select(Escape));
        }

        /// <summary>Keeps letters, digits, '-' and '_' so the ID is safe in file names and CSV cells.</summary>
        public static string SanitizeId(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return string.Empty;
            var sb = new StringBuilder();
            foreach (var c in id.Trim())
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_') sb.Append(c);
            return sb.ToString();
        }

        private static string Escape(string s)
        {
            if (s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0) return s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
    }
}
