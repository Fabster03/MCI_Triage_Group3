using System.Globalization;
using System.Linq;
using MciTriage.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MciTriage.Runtime
{
    /// <summary>
    /// Graphical debriefing on the board after a run: key figures, one row per patient
    /// (your tag vs. correct tag, result, decision time, skipped START steps), triage order
    /// and the most important learning points. Built in code like the rest of the UI.
    /// Coordinates are canvas pixels inside a <see cref="Width"/> x <see cref="Height"/> area.
    /// </summary>
    public class DebriefView : MonoBehaviour
    {
        public const float Width = 1320;
        public const float Height = 760;

        private static readonly Color TileColor = new Color(0.14f, 0.16f, 0.19f, 1f);
        private static readonly Color RowColor = new Color(0.12f, 0.13f, 0.16f, 1f);
        private static readonly Color Good = new Color(0.30f, 0.75f, 0.38f);
        private static readonly Color Bad = new Color(0.92f, 0.30f, 0.27f);
        private static readonly Color Warn = new Color(0.95f, 0.68f, 0.20f);

        // Column x positions of the patient table.
        private const float ColPatient = 0, ColTag = 190, ColCorrect = 360, ColResult = 530, ColTime = 760, ColSteps = 1040;
        private const float BarWidth = 190;

        private RectTransform _root;

        /// <summary>Creates the (empty) view as a child of <paramref name="parent"/> at canvas position x/y.</summary>
        public static DebriefView Create(Transform parent, float x, float y)
        {
            var go = new GameObject("Debriefing", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            UiKit.Place((RectTransform)go.transform, x, y, Width, Height);
            var view = go.AddComponent<DebriefView>();
            view._root = (RectTransform)go.transform;
            return view;
        }

        public void Show(SessionReport report, double timeLimitSeconds, double targetSecondsPerPatient)
        {
            foreach (Transform child in _root) Destroy(child.gameObject);
            var t = _root.transform;

            // --- Key figures --------------------------------------------------------------
            const float tileW = 315, tileH = 120, gap = 20;
            int critical = report.CriticalUnderTriageCount;
            Tile(t, 0 * (tileW + gap), tileW, tileH, $"{report.CorrectCount}/{report.PatientCount}",
                "correct (" + report.Accuracy.ToString("P0", CultureInfo.InvariantCulture) + ")", report.CorrectCount == report.PatientCount ? Good : report.Accuracy >= 0.8 ? Warn : Bad);
            Tile(t, 1 * (tileW + gap), tileW, tileH, critical.ToString(),
                "critical under-triage", critical == 0 ? Good : Bad);
            Tile(t, 2 * (tileW + gap), tileW, tileH, UiKit.FormatTime(report.TotalDurationSeconds),
                double.IsInfinity(timeLimitSeconds) || timeLimitSeconds <= 0 ? "total time" : $"of {UiKit.FormatTime(timeLimitSeconds)} used",
                report.EndReason == EndReasons.TimeLimit ? Warn : UiKit.TextColor);
            Tile(t, 3 * (tileW + gap), tileW, tileH, report.TriagedCount == 0 ? "-" : report.ProtocolAdherenceRate.ToString("P0", CultureInfo.InvariantCulture),
                "all START steps checked", report.ProtocolAdherenceRate >= 0.999 ? Good : Warn);

            // --- Patient table --------------------------------------------------------------
            float y = 140;
            Header(t, ColPatient, y, 180, "Patient");
            Header(t, ColTag, y, 160, "Your tag");
            Header(t, ColCorrect, y, 160, "Correct");
            Header(t, ColResult, y, 220, "Result");
            Header(t, ColTime, y, 270, "Decision time");
            Header(t, ColSteps, y, 280, "Skipped START steps");
            y += 38;

            double maxTime = report.Patients.Where(p => p.DecisionTimeSeconds.HasValue)
                .Select(p => p.DecisionTimeSeconds.Value).DefaultIfEmpty(0).Max();
            double scale = System.Math.Max(maxTime, targetSecondsPerPatient);
            const float rowH = 58;
            for (int i = 0; i < report.Patients.Count; i++)
            {
                var p = report.Patients[i];
                UiKit.Panel(t, 0, y, Width, rowH - 4, i % 2 == 0 ? RowColor : TileColor);
                UiKit.Label(t, ColPatient + 12, y, 170, rowH - 4, p.PatientId, 28, TextAnchor.MiddleLeft, FontStyle.Bold);
                Chip(t, ColTag, y + 7, 150, rowH - 18, p.Assigned);
                Chip(t, ColCorrect, y + 7, 150, rowH - 18, p.ReferenceAtDecision.Category);

                var (text, color) = ResultText(p);
                UiKit.Label(t, ColResult, y, 220, rowH - 4, text, 26, TextAnchor.MiddleLeft, FontStyle.Bold, color);

                if (p.DecisionTimeSeconds.HasValue)
                {
                    float w = Mathf.Max(4, (float)(p.DecisionTimeSeconds.Value / scale) * BarWidth);
                    UiKit.Panel(t, ColTime, y + 17, BarWidth, rowH - 38, new Color(1, 1, 1, 0.08f));
                    UiKit.Panel(t, ColTime, y + 17, w, rowH - 38, p.ExceededTargetTime ? Warn : new Color(0.35f, 0.6f, 0.9f));
                    UiKit.Label(t, ColTime + BarWidth + 10, y, 80, rowH - 4, $"{p.DecisionTimeSeconds.Value:0} s", 24);
                }
                else
                {
                    UiKit.Label(t, ColTime, y, 270, rowH - 4, "-", 24, TextAnchor.MiddleLeft, FontStyle.Normal, UiKit.MutedText);
                }

                string steps = p.Outcome == TriageOutcome.NotTriaged ? "-"
                    : p.MissingSteps.Count == 0 ? "none"
                    : string.Join(", ", p.MissingSteps.Select(DebriefNotes.Step));
                UiKit.Label(t, ColSteps, y, Width - ColSteps - 8, rowH - 4, steps, 22, TextAnchor.MiddleLeft, FontStyle.Normal,
                    p.MissingSteps.Count == 0 || p.Outcome == TriageOutcome.NotTriaged ? UiKit.MutedText : Warn);
                y += rowH;
            }

            // --- Triage order ------------------------------------------------------------------
            y += 8;
            UiKit.Label(t, 0, y, 150, 44, "Order", 26, TextAnchor.MiddleLeft, FontStyle.Bold, UiKit.MutedText);
            float x = 150;
            if (report.TriageOrder.Count == 0)
                UiKit.Label(t, x, y, 600, 44, "no patient tagged", 24, TextAnchor.MiddleLeft, FontStyle.Normal, UiKit.MutedText);
            for (int i = 0; i < report.TriageOrder.Count; i++)
            {
                var id = report.TriageOrder[i];
                var cat = report.Patients.FirstOrDefault(p => p.PatientId == id)?.Assigned ?? TriageCategory.None;
                var chip = UiKit.Panel(t, x, y + 2, 90, 40, TriageColors.Get(cat));
                if (cat == TriageCategory.Expectant) AddOutline(chip);
                UiKit.Label(chip.transform, 0, 0, 90, 40, id, 24, TextAnchor.MiddleCenter, FontStyle.Bold, TriageColors.TextOn(cat));
                x += 90;
                if (i < report.TriageOrder.Count - 1)
                {
                    UiKit.Label(t, x, y, 40, 44, ">", 26, TextAnchor.MiddleCenter, FontStyle.Bold, UiKit.MutedText);
                    x += 40;
                }
            }
            y += 54;

            // --- Learning points ---------------------------------------------------------------
            var notes = DebriefNotes.Build(report, max: 4);
            float noteH = (Height - y) / Mathf.Max(1, notes.Count);
            noteH = Mathf.Min(noteH, 44);
            foreach (var note in notes)
            {
                UiKit.Label(t, 0, y, Width, noteH, "• " + note, 23, TextAnchor.MiddleLeft);
                y += noteH;
            }
        }

        // ------------------------------------------------------------------ elements

        private static void Tile(Transform parent, float x, float w, float h, string value, string caption, Color valueColor)
        {
            UiKit.Panel(parent, x, 0, w, h, TileColor);
            UiKit.Label(parent, x, 6, w, 70, value, 54, TextAnchor.MiddleCenter, FontStyle.Bold, valueColor);
            UiKit.Label(parent, x, 76, w, 38, caption, 24, TextAnchor.MiddleCenter, FontStyle.Normal, UiKit.MutedText);
        }

        private static void Header(Transform parent, float x, float y, float w, string text) =>
            UiKit.Label(parent, x + 12, y, w, 34, text, 22, TextAnchor.MiddleLeft, FontStyle.Bold, UiKit.MutedText);

        private static void Chip(Transform parent, float x, float y, float w, float h, TriageCategory category)
        {
            if (category == TriageCategory.None)
            {
                UiKit.Label(parent, x + 12, y, w, h, "none", 24, TextAnchor.MiddleLeft, FontStyle.Normal, UiKit.MutedText);
                return;
            }
            var chip = UiKit.Panel(parent, x, y, w, h, TriageColors.Get(category));
            if (category == TriageCategory.Expectant) AddOutline(chip);
            UiKit.Label(chip.transform, 0, 0, w, h, category.ColorName().ToUpperInvariant(), 24, TextAnchor.MiddleCenter,
                FontStyle.Bold, TriageColors.TextOn(category));
        }

        /// <summary>Black chips would vanish on the dark board.</summary>
        private static void AddOutline(Image image)
        {
            var outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            outline.effectDistance = new Vector2(2, -2);
        }

        public static (string text, Color color) ResultText(PatientResult p)
        {
            switch (p.Outcome)
            {
                case TriageOutcome.Correct:
                    return p.OutdatedAtEnd ? ("Correct, then worse", Warn) : ("Correct", Good);
                case TriageOutcome.UnderTriage:
                    return p.CriticalUnderTriage ? ("CRITICAL under", Bad) : ("Under-triage", Bad);
                case TriageOutcome.OverTriage:
                    return ("Over-triage", Warn);
                default:
                    return ("Not tagged", UiKit.MutedText);
            }
        }
    }
}
