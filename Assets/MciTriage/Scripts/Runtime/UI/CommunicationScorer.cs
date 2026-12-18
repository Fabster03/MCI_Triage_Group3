using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace MciTriage.Runtime
{
    [System.Serializable]
    public class CommunicationResult
    {
        public int patientIdScore;       // 0 or 2
        public int triageCategoryScore;  // 0 or 2
        public int clinicalFindingScore; // 0, 1, or 2
        public int actionRequestScore;   // 0 or 2
        public int brevityScore;         // 0, 1, or 2
        public int total;                // 0-10
        public bool gamingDetected;
        public string feedback;
        public string rawMessage;
        public int wordCount;
        public float timeTaken;

        public override string ToString() =>
            $"Score={total}/10 | ID={patientIdScore} Cat={triageCategoryScore} " +
            $"Find={clinicalFindingScore} Act={actionRequestScore} Brev={brevityScore} " +
            $"| Words={wordCount} | Gaming={gamingDetected}";
    }

    /// <summary>
    /// Deterministic, keyword-based scoring of a short radio report
    /// (patient ID, triage category, findings, action request, brevity).
    /// Keywords match whole words only, so "red" does not match "required".
    /// Overlapping keywords are counted once, longest first
    /// ("not breathing" is one finding, not two).
    /// </summary>
    public class CommunicationScorer : MonoBehaviour
    {
        [Header("Rule Configuration")]
        public int maxWords = 30;
        public int brevityThreshold = 15; // words for full brevity points

        [Header("Keyword Lists (lowercase, whole words)")]
        public List<string> patientIdKeywords = new List<string> {
            "p01", "p02", "p03", "p04", "p05",
            "patient 1", "patient 2", "patient 3", "patient 4", "patient 5"
        };
        public List<string> triageKeywords = new List<string> {
            "red", "yellow", "green", "black",
            "priority 1", "priority 2", "priority 3", "priority 4",
            "p1", "p2", "p3", "p4"
        };
        public List<string> clinicalKeywords = new List<string> {
            "breathing", "not breathing", "unconscious", "conscious",
            "fracture", "chest", "pulse", "airway", "bleeding",
            "walking", "respiratory", "capillary", "mental"
        };
        public List<string> actionKeywords = new List<string> {
            "need", "send", "request", "stretcher", "ambulance",
            "help", "evacuate", "transport", "backup"
        };

        static readonly Regex WordPattern = new Regex(@"[\p{L}\p{N}]+");

        public CommunicationResult Evaluate(string message, float timeTaken)
        {
            var result = new CommunicationResult
            {
                rawMessage = message,
                timeTaken = timeTaken
            };
            if (string.IsNullOrWhiteSpace(message))
            {
                result.feedback = "Empty message. Nothing was transmitted.";
                return result;
            }

            string lower = message.ToLowerInvariant().Trim();
            string[] words = WordPattern.Matches(lower).Cast<Match>().Select(m => m.Value).ToArray();
            result.wordCount = words.Length;

            // R1: Patient ID
            result.patientIdScore = CountUniqueHits(lower, patientIdKeywords) > 0 ? 2 : 0;

            // R2: Triage Category
            result.triageCategoryScore = CountUniqueHits(lower, triageKeywords) > 0 ? 2 : 0;

            // R3: Clinical Findings (1 point per finding, max 2)
            result.clinicalFindingScore = Mathf.Clamp(CountUniqueHits(lower, clinicalKeywords), 0, 2);

            // R4: Action Request
            result.actionRequestScore = CountUniqueHits(lower, actionKeywords) > 0 ? 2 : 0;

            // R5: Brevity
            if (result.wordCount <= brevityThreshold) result.brevityScore = 2;
            else if (result.wordCount <= maxWords) result.brevityScore = 1;
            else result.brevityScore = 0;

            // Gaming detection: any word (3+ letters) repeated 3+ times
            result.gamingDetected = DetectGaming(words);

            result.total = result.patientIdScore + result.triageCategoryScore
                         + result.clinicalFindingScore + result.actionRequestScore
                         + result.brevityScore;

            if (result.gamingDetected)
            {
                result.total = 0;
                result.feedback = "Gaming detected: repeated words. Message ignored.";
            }
            else
            {
                result.feedback = BuildFeedback(result);
            }

            return result;
        }

        /// <summary>
        /// Counts how many distinct keywords occur as whole words. Longer keywords are
        /// matched first and their text is consumed, so overlaps are not double-counted.
        /// </summary>
        static int CountUniqueHits(string text, IEnumerable<string> keywords)
        {
            if (keywords == null) return 0;
            int count = 0;
            string remaining = text;
            foreach (var kw in keywords.Where(k => !string.IsNullOrWhiteSpace(k))
                                       .Select(k => k.Trim().ToLowerInvariant())
                                       .Distinct()
                                       .OrderByDescending(k => k.Length))
            {
                var rx = new Regex(@"\b" + Regex.Escape(kw) + @"\b");
                if (!rx.IsMatch(remaining)) continue;
                count++;
                remaining = rx.Replace(remaining, m => new string(' ', m.Length));
            }
            return count;
        }

        static bool DetectGaming(string[] words)
        {
            var counts = new Dictionary<string, int>();
            foreach (var w in words)
            {
                if (w.Length < 3) continue;
                counts[w] = counts.TryGetValue(w, out int c) ? c + 1 : 1;
                if (counts[w] >= 3) return true;
            }
            return false;
        }

        string BuildFeedback(CommunicationResult r)
        {
            var lines = new List<string>();
            if (r.patientIdScore == 0) lines.Add("Missing patient ID.");
            if (r.triageCategoryScore == 0) lines.Add("Missing triage category.");
            if (r.clinicalFindingScore < 2) lines.Add("Add more clinical findings (e.g., breathing, consciousness).");
            if (r.actionRequestScore == 0) lines.Add("Missing action request (e.g., need stretcher).");
            if (r.brevityScore == 0) lines.Add($"Message too long — keep under {maxWords} words.");
            if (lines.Count == 0) lines.Add("Excellent report — all elements present.");
            return string.Join(" ", lines);
        }
    }
}
