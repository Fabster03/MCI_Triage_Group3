using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MciTriage.Core;
using UnityEngine;

namespace MciTriage.Runtime
{
    /// <summary>Everything that happened with one utterance.</summary>
    public sealed class VoiceTurn
    {
        public int PatientNumber;
        public string Transcript = string.Empty;
        public VoiceExtraction Extraction = new VoiceExtraction();
        public IReadOnlyDictionary<VoiceField, bool> Correct = new Dictionary<VoiceField, bool>();
        public VoiceScore Score;

        /// <summary>The computer asked "Please repeat that."</summary>
        public bool AskedToRepeat;

        /// <summary>Why the offline rules were used, or why nothing was recognized. Empty if all went well.</summary>
        public string Problem = string.Empty;
    }

    /// <summary>Writes one JSON line per utterance. Only text is stored, never the recording.</summary>
    public static class VoiceLog
    {
        [Serializable]
        private class Line
        {
            public string time, transcript, problem, score;
            public int patient, points;
            public bool askedToRepeat;
            public string[] facts, unclear, rejected;
        }

        public static string ToJson(VoiceTurn t, DateTime time) => JsonUtility.ToJson(new Line
        {
            time = time.ToString("yyyy-MM-ddTHH:mm:ss"),
            transcript = t.Transcript,
            problem = t.Problem,
            patient = t.PatientNumber,
            score = t.Score?.ToString() ?? string.Empty,
            points = t.Score?.Total ?? 0,
            askedToRepeat = t.AskedToRepeat,
            facts = t.Extraction.Facts.Select(f => $"{f} \"{f.Evidence}\" {(t.Correct.TryGetValue(f.Field, out var ok) ? ok ? "correct" : "wrong" : "not counted")}").ToArray(),
            unclear = t.Extraction.Ambiguous.Select(VoiceSchema.NameOf).ToArray(),
            rejected = t.Extraction.Rejected.ToArray(),
        });

        public static void Append(string path, VoiceTurn turn)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.AppendAllText(path, ToJson(turn, DateTime.Now) + "\n");
            }
            catch (Exception e)
            {
                Debug.LogError($"[MCI] Could not write voice log: {e.Message}");
            }
        }
    }
}
