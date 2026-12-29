using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace MciTriage.Core
{
    /// <summary>
    /// Offline fallback without a language model, and cross-check for its answers.
    /// Understands common phrasings only and marks a field as ambiguous when unsure.
    /// </summary>
    public static class RuleBasedExtractor
    {
        private const RegexOptions Opt = RegexOptions.CultureInvariant;

        private static readonly Regex Unsure = new Regex(
            @"\b(?:maybe|might|perhaps|possibly|probably|not sure|unsure|i think|i guess|could be|unclear|can not tell|can not really tell|hard to (?:say|tell)|wait|check again|not certain)\b", Opt);

        private static readonly Regex Over = new Regex(@"\b(?:over|above|more than|greater than|faster than|higher than|longer than)\s+(\d+(?:\.\d+)?)", Opt);
        private static readonly Regex Under = new Regex(@"\b(?:under|below|less than|slower than|lower than|shorter than)\s+(\d+(?:\.\d+)?)", Opt);
        private static readonly Regex Number = new Regex(@"\b\d+(?:\.\d+)?\b", Opt);

        private static readonly Regex Breath = new Regex(@"\b(?:breath(?:ing|es|e|s)?|chest (?:is |does not |not )?(?:rising|rise|rises|moving|move|moves))\b", Opt);
        private static readonly Regex Rate = new Regex(@"\b(?:respirat\w+|breath\w*|(?:per|a|times a) minute)\b", Opt);
        private static readonly Regex AirwayOpened = new Regex(
            @"\b(?:open(?:ed|ing)?|reposition(?:ed|ing)?|clear(?:ed|ing)?|after)\b[^.!?]*\bairway\b|\bairway\b[^.!?]*\b(?:open(?:ed)?|reposition(?:ed|ing)?|maneuver|clear(?:ed)?)\b", Opt);
        private static readonly Regex HeartRate = new Regex(@"\b(?:heart|pulse (?:rate|is|of|at) \d)", Opt);
        private static readonly Regex Walk = new Regex(@"\bwalk(?:s|ing|ed)?\b", Opt);
        private static readonly Regex Stand = new Regex(@"\bstand(?:s|ing)?\b", Opt);
        private static readonly Regex Responsive = new Regex(
            @"\b(?:awake|alert|conscious|responsive|respon(?:d|ds|ding|se)|react(?:s|ing|ion)?|answer(?:s|ing)?|talk(?:s|ing)?|speak(?:s|ing)?(?= to me| with me)|squeeze(?:s)?|(?:follow(?:s|ing)?|obey(?:s|ing)?)\b.*\b(?:command|commands|instruction|instructions|order|orders))\b", Opt);
        private static readonly Regex Unresponsive = new Regex(@"\b(?:unconscious|unresponsive|passed out)\b", Opt);
        private static readonly Regex Colour = new Regex(@"\b(?:red|yellow|green|black)\b", Opt);
        private static readonly Regex PatientNumber = new Regex(@"\bpatient (?:number )?(\d+)\b", Opt);
        private static readonly Regex Request = new Regex(
            @"\b(?:stretcher|(?<!to the )ambulance|transport|backup|evacuate|evacuation)\b|\b(?:need|send|request)\b.*\bhelp\b", Opt);

        public static VoiceExtraction Extract(string transcript)
        {
            var result = new VoiceExtraction();
            foreach (var sentence in VoiceText.Sentences(VoiceText.WithoutQuestions(VoiceText.Normalize(transcript))))
            {
                var found = new VoiceExtraction();
                bool airway = AirwayOpened.IsMatch(sentence);
                foreach (var clause in Regex.Split(sentence, @"[,;.!](?!\d)|\bbut\b|\band\b|\bthen\b"))
                    if (clause.Trim().Length > 0) ReadClause(clause.Trim(), airway, found);

                foreach (var fact in found.Facts)
                {
                    if (Unsure.IsMatch(sentence) && fact.Field != VoiceField.Patient) VoiceFactValidator.MarkAmbiguous(result, fact.Field);
                    else VoiceFactValidator.Add(result, fact);
                }
                foreach (var field in found.Ambiguous) VoiceFactValidator.MarkAmbiguous(result, field);
            }
            return result;
        }

        private static void ReadClause(string clause, bool airwayOpened, VoiceExtraction r)
        {
            void Add(VoiceField field, string value) => VoiceFactValidator.Add(r, new VoiceFact(field, value, clause));

            int negations = VoiceText.CountNegations(clause);
            void AddYesNo(VoiceField field, bool positiveWord = true)
            {
                if (negations > 1) VoiceFactValidator.MarkAmbiguous(r, field);
                else Add(field, positiveWord == (negations == 0) ? VoiceSchema.Yes : VoiceSchema.No);
            }

            foreach (Match m in PatientNumber.Matches(clause)) Add(VoiceField.Patient, m.Groups[1].Value);
            foreach (Match m in Colour.Matches(clause))
                if (negations == 0) Add(VoiceField.Triage, m.Value);
            if (Request.IsMatch(clause) && negations == 0) Add(VoiceField.Request, VoiceSchema.Yes);

            // "was not breathing" describes the past, not the current finding.
            bool past = Regex.IsMatch(clause, @"\b(?:was|were)\b");
            if (Breath.IsMatch(clause) && !past)
                AddYesNo(airwayOpened ? VoiceField.BreathingAfterAirway : VoiceField.Breathing);

            if (Rate.IsMatch(clause) && !HeartRate.IsMatch(clause))
                AddMeasurement(VoiceField.RespiratoryRate, 30, VoiceSchema.Over30, VoiceSchema.Under30);
            if (Regex.IsMatch(clause, @"\brefill\b"))
                AddMeasurement(VoiceField.CapillaryRefill, 2, VoiceSchema.Over2, VoiceSchema.Under2);

            if (Regex.IsMatch(clause, @"\bpulse\b") && !HeartRate.IsMatch(clause)) AddYesNo(VoiceField.RadialPulse);
            // "I am walking to the next patient" is about the trainee.
            if (Walk.IsMatch(clause) && !Regex.IsMatch(clause, @"\bi (?:am |will |can )?walk")) AddYesNo(VoiceField.Walking);
            else if (Stand.IsMatch(clause) && negations == 1) Add(VoiceField.Walking, VoiceSchema.No);

            if (Unresponsive.IsMatch(clause)) AddYesNo(VoiceField.Consciousness, false);
            else if (Responsive.IsMatch(clause)) AddYesNo(VoiceField.Consciousness);

            void AddMeasurement(VoiceField field, double threshold, string over, string under)
            {
                var o = Over.Match(clause);
                var u = Under.Match(clause);
                if (o.Success || u.Success)
                {
                    // Only the START threshold itself is meaningful; "over 25" does not say on which side of 30 it is.
                    if (negations > 0) VoiceFactValidator.MarkAmbiguous(r, field);
                    else if (o.Success && Is(o, threshold)) Add(field, over);
                    else if (u.Success && Is(u, threshold)) Add(field, under);
                    return;
                }
                var numbers = Number.Matches(PatientNumber.Replace(clause, "")).Cast<Match>().Select(m => m.Value).Distinct().ToList();
                if (numbers.Count == 1 && negations == 0) Add(field, numbers[0]);
                else if (numbers.Count > 1) VoiceFactValidator.MarkAmbiguous(r, field);
            }
        }

        private static bool Is(Match m, double threshold) =>
            double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) == threshold;
    }
}
