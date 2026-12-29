using System;
using System.Collections.Generic;
using System.Linq;

namespace MciTriage.Core
{
    /// <summary>Ground truth for one utterance: the examined patient at the moment the trainee spoke.</summary>
    public sealed class VoiceContext
    {
        /// <summary>Number of the patient the trainee is examining, e.g. 3 for "P03".</summary>
        public int PatientNumber;
        public PatientFindings Findings;
        public bool AirwayOpened;
        public TriageCategory Reference;

        public bool BreathingNow => Findings.IsBreathing || (AirwayOpened && Findings.BreathesAfterAirwayRepositioning);
    }

    /// <summary>Score of one patient. Same criteria and points as the text prototype (CommunicationScorer), 0-10.</summary>
    public sealed class VoiceScore
    {
        public int PatientId;      // 0 or 2
        public int TriageCategory; // 0 or 2
        public int Findings;       // 1 per correct finding, max 2
        public int ActionRequest;  // 0 or 2
        public int Brevity;        // 0, 1 or 2
        public int Total => PatientId + TriageCategory + Findings + ActionRequest + Brevity;

        public override string ToString() =>
            $"{Total}/10 (id {PatientId}, category {TriageCategory}, findings {Findings}, request {ActionRequest}, brevity {Brevity})";
    }

    /// <summary>
    /// Collects the spoken statements about one patient and scores them. Deterministic: the same
    /// facts and patient data always give the same score. Differences to CommunicationScorer:
    /// only correct statements score, filler words do not trigger the repetition lock, each
    /// criterion counts once per patient, and the longest utterance decides about brevity.
    /// </summary>
    public sealed class VoiceReportScorer
    {
        public const int MaxWords = 30;
        public const int BrevityThreshold = 15;

        private static readonly HashSet<string> FillerWords = new HashSet<string>
        {
            "the", "and", "but", "his", "her", "him", "she", "they", "this", "that", "has", "have", "are", "was", "not",
            "can", "for", "with", "you", "now", "patient",
        };

        private readonly Dictionary<VoiceField, bool> _latest = new Dictionary<VoiceField, bool>();
        private int _longestUtterance;

        /// <summary>
        /// Adds one utterance. The latest statement about a field replaces the earlier one, so a
        /// corrected mistake counts and guessing both values does not help.
        /// </summary>
        /// <returns>Whether each accepted fact is correct, for the log.</returns>
        public IReadOnlyDictionary<VoiceField, bool> Add(string transcript, VoiceExtraction extraction, VoiceContext context)
        {
            var checkedFacts = new Dictionary<VoiceField, bool>();
            if (extraction.Facts.Count == 0 || IsRepetitive(transcript)) return checkedFacts;

            foreach (var fact in extraction.Facts)
                _latest[fact.Field] = checkedFacts[fact.Field] = IsCorrect(fact, context);
            _longestUtterance = Math.Max(_longestUtterance, RawWords(transcript).Length);
            return checkedFacts;
        }

        public VoiceScore Score
        {
            get
            {
                bool Correct(VoiceField f) => _latest.TryGetValue(f, out var ok) && ok;
                var score = new VoiceScore
                {
                    PatientId = Correct(VoiceField.Patient) ? 2 : 0,
                    TriageCategory = Correct(VoiceField.Triage) ? 2 : 0,
                    ActionRequest = Correct(VoiceField.Request) ? 2 : 0,
                    Findings = Math.Min(2, _latest.Count(p => p.Value && IsFinding(p.Key))),
                };
                // A short but wrong or empty report earns nothing.
                if (_latest.Values.Any(ok => ok))
                    score.Brevity = _longestUtterance <= BrevityThreshold ? 2 : _longestUtterance <= MaxWords ? 1 : 0;
                return score;
            }
        }

        public static bool IsFinding(VoiceField field) =>
            field != VoiceField.Patient && field != VoiceField.Triage && field != VoiceField.Request;

        public static bool IsCorrect(VoiceFact fact, VoiceContext c)
        {
            bool yes = fact.Value == VoiceSchema.Yes;
            switch (fact.Field)
            {
                case VoiceField.Patient: return VoiceText.TryNumber(fact.Value, out var id) && id == c.PatientNumber;
                case VoiceField.Walking: return yes == c.Findings.CanWalk;
                case VoiceField.Breathing: return yes == c.BreathingNow;
                case VoiceField.BreathingAfterAirway: return c.AirwayOpened && yes == c.BreathingNow;
                case VoiceField.RespiratoryRate:
                    if (!c.BreathingNow) return fact.Value == "0";
                    if (fact.Value == VoiceSchema.Over30) return c.Findings.RespiratoryRate > StartTriageEngine.RespiratoryRateThreshold;
                    if (fact.Value == VoiceSchema.Under30) return c.Findings.RespiratoryRate <= StartTriageEngine.RespiratoryRateThreshold;
                    return VoiceText.TryNumber(fact.Value, out var rate) && rate == c.Findings.RespiratoryRate;
                case VoiceField.RadialPulse: return yes == c.Findings.HasRadialPulse;
                case VoiceField.CapillaryRefill:
                    if (fact.Value == VoiceSchema.Over2) return c.Findings.CapillaryRefillSeconds > StartTriageEngine.CapillaryRefillThresholdSeconds;
                    if (fact.Value == VoiceSchema.Under2) return c.Findings.CapillaryRefillSeconds <= StartTriageEngine.CapillaryRefillThresholdSeconds;
                    return VoiceText.TryNumber(fact.Value, out var crt) && Math.Abs(crt - c.Findings.CapillaryRefillSeconds) < 0.05;
                case VoiceField.Consciousness: return yes == c.Findings.FollowsCommands;
                case VoiceField.Triage: return fact.Value == c.Reference.ColorName().ToLowerInvariant();
                case VoiceField.Request: return yes;
                default: return false;
            }
        }

        /// <summary>Any word with 3+ letters said 3+ times, except filler words.</summary>
        public static bool IsRepetitive(string transcript) =>
            RawWords(transcript).Where(w => w.Length >= 3 && !FillerWords.Contains(w)).GroupBy(w => w).Any(g => g.Count() >= 3);

        private static string[] RawWords(string transcript) =>
            System.Text.RegularExpressions.Regex.Matches((transcript ?? string.Empty).ToLowerInvariant(), @"[\p{L}\p{N}]+")
                .Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value).ToArray();
    }
}
