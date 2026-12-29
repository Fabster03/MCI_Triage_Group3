using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MciTriage.Core
{
    /// <summary>
    /// Gate between the language model and the simulation. A candidate only passes if the
    /// field and value are allowed and its quote was really said. It is then compared with the
    /// offline rules; if both disagree, the field is ambiguous and the trainee is asked to repeat.
    /// </summary>
    public static class VoiceFactValidator
    {
        // Small models tend to conclude "cannot walk" from an injury or a request from a hazard.
        // These fields therefore need a word that is really about the topic.
        private static readonly Regex Mobility = new Regex(
            @"\b(?:walk\w*|stand\w*|stood|stroll\w*|run|runs|running|limp(?:s|ing)|steps?|foot|feet|(?:get|gets|got|getting) up|mobile|ambula(?:te|tes|ting|tory))\b");
        private static readonly Regex Immobile = new Regex(@"\b(?:too|unable|fail\w*|refus\w*|immobile)\b");
        private static readonly Regex Asking = new Regex(
            @"\b(?:need\w*|send|request\w*|get|bring|call\w*|help|hospital|transport\w*|evacuat\w*|stretcher|(?<!to the )ambulance|backup|crew)\b");
        private static readonly Regex AirwayAction = new Regex(
            @"\b(?:airway|head|chin|jaw|neck|tilt\w*|reposition\w*)\b");

        /// <param name="candidates">Untrusted model output as (field, value, evidence).</param>
        /// <param name="ambiguousFields">Fields the model marked as unclear.</param>
        public static VoiceExtraction Validate(string transcript,
            IEnumerable<(string field, string value, string evidence)> candidates, IEnumerable<string> ambiguousFields)
        {
            var result = new VoiceExtraction();
            var said = VoiceText.WithoutQuestions(VoiceText.Normalize(transcript));

            foreach (var (name, rawValue, evidence) in candidates)
            {
                var value = (rawValue ?? string.Empty).Trim().ToLowerInvariant();
                if (!VoiceSchema.TryParseField(name, out var field)) result.Rejected.Add($"{name}: unknown field");
                else if (!VoiceSchema.IsValidValue(field, value)) result.Rejected.Add($"{name}={value}: invalid value");
                else if (!VoiceText.IsQuoted(evidence, said)) result.Rejected.Add($"{name}={value}: quote not said");
                else if (VoiceText.TryNumber(value, out _) && !NumberWasSaid(value, said))
                    result.Rejected.Add($"{name}={value}: number not said");
                else if (!IsOnTopic(field, value, said)) result.Rejected.Add($"{name}={value}: topic not mentioned");
                else if (field == VoiceField.Breathing && IsPast(evidence, said)) result.Rejected.Add($"{name}={value}: describes the past");
                // Without a mentioned airway manoeuvre it is the normal breathing check.
                else if (field == VoiceField.BreathingAfterAirway && !AirwayAction.IsMatch(said))
                    Add(result, new VoiceFact(VoiceField.Breathing, value, evidence));
                else Add(result, new VoiceFact(field, value, evidence));
            }

            foreach (var name in ambiguousFields)
                if (VoiceSchema.TryParseField(name, out var field)) MarkAmbiguous(result, field);
            return result;
        }

        /// <summary>Combines model and rules. Agreement or a single source is accepted, disagreement is ambiguous.</summary>
        public static VoiceExtraction Merge(VoiceExtraction model, VoiceExtraction rules)
        {
            var result = new VoiceExtraction();
            result.Rejected.AddRange(model.Rejected);
            foreach (var fact in rules.Facts.Concat(model.Facts)) Add(result, fact);
            foreach (var field in rules.Ambiguous.Concat(model.Ambiguous)) MarkAmbiguous(result, field);
            return result;
        }

        internal static void Add(VoiceExtraction result, VoiceFact fact)
        {
            if (result.Ambiguous.Contains(fact.Field)) return;
            var existing = result.Facts.FirstOrDefault(f => f.Field == fact.Field);
            if (existing == null) result.Facts.Add(fact);
            else if (!SameValue(existing, fact, out var better)) MarkAmbiguous(result, fact.Field);
            else if (better != existing) result.Facts[result.Facts.IndexOf(existing)] = better;
        }

        internal static void MarkAmbiguous(VoiceExtraction result, VoiceField field)
        {
            result.Facts.RemoveAll(f => f.Field == field);
            if (!result.Ambiguous.Contains(field)) result.Ambiguous.Add(field);
        }

        /// <summary>"36" and "over_30" do not contradict each other; the number is the more precise fact.</summary>
        private static bool SameValue(VoiceFact a, VoiceFact b, out VoiceFact better)
        {
            better = a;
            if (a.Value == b.Value) return true;
            bool aNumber = VoiceText.TryNumber(a.Value, out var x), bNumber = VoiceText.TryNumber(b.Value, out var y);
            if (aNumber && bNumber) return x == y;
            if (aNumber == bNumber) return false;
            better = aNumber ? a : b;
            var number = aNumber ? x : y;
            switch ((aNumber ? b : a).Value)
            {
                case VoiceSchema.Over30: return number > StartTriageEngine.RespiratoryRateThreshold;
                case VoiceSchema.Under30: return number <= StartTriageEngine.RespiratoryRateThreshold;
                case VoiceSchema.Over2: return number > StartTriageEngine.CapillaryRefillThresholdSeconds;
                case VoiceSchema.Under2: return number <= StartTriageEngine.CapillaryRefillThresholdSeconds;
                default: return false;
            }
        }

        private static bool IsOnTopic(VoiceField field, string value, string said)
        {
            if (field == VoiceField.Request) return Asking.IsMatch(said);
            if (field != VoiceField.Walking) return true;
            return Mobility.IsMatch(said) &&
                   (value == VoiceSchema.Yes || VoiceText.CountNegations(said) > 0 || Immobile.IsMatch(said));
        }

        /// <summary>"She was not breathing, but now she breathes": only the current finding counts.</summary>
        private static bool IsPast(string evidence, string said)
        {
            var quote = VoiceText.Normalize(evidence);
            return Regex.IsMatch(quote, @"\b(?:was|were)\b") || Regex.IsMatch(said, @"\b(?:was|were) " + Regex.Escape(quote));
        }

        private static bool NumberWasSaid(string value, string said) =>
            VoiceText.TryNumber(value, out var n) &&
            VoiceText.Words(said).Any(w => VoiceText.TryNumber(w, out var x) && x == n);
    }
}
