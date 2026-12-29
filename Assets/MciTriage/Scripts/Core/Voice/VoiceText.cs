using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace MciTriage.Core
{
    /// <summary>Text normalisation shared by the quote check and the offline extractor.</summary>
    public static class VoiceText
    {
        private static readonly string[] Ones =
        {
            "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve",
            "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen",
        };

        private static readonly string[] Tens =
            { "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety" };

        private static readonly Regex Negation =
            new Regex(@"\b(?:not|no|never|without|stopped|stops|unable|absent|missing|gone|lost|nothing|neither|nor|too \w+(?= to\b))\b");

        // Words that carry no content of their own when a quote is compared with the transcript.
        private static readonly HashSet<string> StopWords = new HashSet<string>
        {
            "a", "an", "the", "is", "are", "was", "be", "he", "she", "it", "they", "him", "her", "his", "their", "my",
            "your", "me", "i", "you", "this", "that", "does", "do", "did", "and", "of", "to", "at", "in", "on", "there",
            "has", "have", "had", "can", "will", "am", "no", "not", "still", "now",
        };

        public static bool TryNumber(string s, out double number) =>
            double.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out number);

        /// <summary>Lower case, contractions and number words expanded; keeps . , ; ! ? as separate characters.</summary>
        public static string Normalize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var s = text.ToLowerInvariant().Replace('\u2019', '\'').Replace('-', ' ');
            s = Regex.Replace(s, @"\bcannot\b|\bcan't\b", "can not");
            s = Regex.Replace(s, @"\bwon't\b", "will not");
            s = Regex.Replace(s, @"n't\b", " not");
            s = Regex.Replace(s, @"\b(he|she|it|there|that|who|what|where)'s\b", "$1 is");
            s = Regex.Replace(s, @"'m\b", " am");
            s = Regex.Replace(s, @"'re\b", " are");
            s = Regex.Replace(s, @"'ve\b", " have");
            s = Regex.Replace(s, @"[^a-z0-9.,;!? ]", " ");

            var ones = string.Join("|", Ones.Skip(1).Take(9));
            s = Regex.Replace(s, $@"\b({string.Join("|", Tens)})(?: ({ones}))?\b", m =>
                ((System.Array.IndexOf(Tens, m.Groups[1].Value) + 2) * 10 +
                 (m.Groups[2].Success ? System.Array.IndexOf(Ones, m.Groups[2].Value) : 0)).ToString(CultureInfo.InvariantCulture));
            // "one" is mostly a pronoun ("this one", "the next one"), so it is only a number next to "patient" or "second".
            s = Regex.Replace(s, $@"\b({string.Join("|", Ones.Where(o => o != "one"))})\b", m =>
                System.Array.IndexOf(Ones, m.Value).ToString(CultureInfo.InvariantCulture));
            s = Regex.Replace(s, @"\bpatient (number )?one\b", "patient ${1}1");
            s = Regex.Replace(s, @"\bone (?=seconds?\b)", "1 ");
            s = Regex.Replace(s, @"\bone and a half\b", "1.5");
            s = Regex.Replace(s, @"\b(\d+) and a half\b", "$1.5");
            s = Regex.Replace(s, @"\b(\d+) point (\d)\b", "$1.$2");
            return Regex.Replace(s, @"\s+", " ").Trim();
        }

        public static int CountNegations(string normalized) => Negation.Matches(normalized).Count;

        /// <summary>Sentences of a normalised text, including their end mark.</summary>
        public static IEnumerable<string> Sentences(string normalized) =>
            Regex.Matches(normalized, @"(?:[^.!?]|\.(?=\d))+[.!?]*").Cast<Match>().Select(m => m.Value.Trim()).Where(x => x.Length > 0);

        /// <summary>Removes questions: "Can you hear me?" is not a finding.</summary>
        public static string WithoutQuestions(string normalized) =>
            string.Join(" ", Sentences(normalized).Where(s => !s.EndsWith("?")));

        public static string[] Words(string normalized) =>
            Regex.Matches(normalized, @"\d+(?:\.\d+)?|[a-z0-9]+").Cast<Match>().Select(m => m.Value).ToArray();

        /// <summary>
        /// Whether a quote is backed by the transcript. The model may shorten or bend a quote
        /// ("answers questions"), but every content word and every number must have been said.
        /// </summary>
        public static bool IsQuoted(string quote, string transcript)
        {
            var q = Normalize(quote);
            var t = Normalize(transcript);
            var content = Words(q).Where(w => !StopWords.Contains(w)).ToList();
            if (content.Count == 0) return false;
            if (CountNegations(q) > 0 && CountNegations(t) == 0) return false;
            var said = new HashSet<string>(Words(t).Select(Stem));
            return content.All(w => said.Contains(Stem(w)));
        }

        public static string Stem(string word)
        {
            foreach (var suffix in new[] { "ing", "es", "ed", "s", "e" })
                if (word.EndsWith(suffix) && word.Length - suffix.Length >= 3)
                    return word.Substring(0, word.Length - suffix.Length);
            return word;
        }
    }
}
