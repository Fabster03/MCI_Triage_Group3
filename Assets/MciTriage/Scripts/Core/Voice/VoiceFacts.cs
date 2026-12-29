using System;
using System.Collections.Generic;
using System.Linq;

namespace MciTriage.Core
{
    /// <summary>What a spoken statement can be about.</summary>
    public enum VoiceField
    {
        Patient,
        Walking,
        Breathing,
        BreathingAfterAirway,
        RespiratoryRate,
        RadialPulse,
        CapillaryRefill,
        Consciousness,
        Triage,
        Request,
    }

    /// <summary>One statement of the trainee, e.g. Breathing = "no", with the words it is based on.</summary>
    public sealed class VoiceFact
    {
        public VoiceField Field { get; }

        /// <summary>Always one of the values allowed by <see cref="VoiceSchema.IsValidValue"/>.</summary>
        public string Value { get; }
        public string Evidence { get; }

        public VoiceFact(VoiceField field, string value, string evidence)
        {
            Field = field;
            Value = value ?? string.Empty;
            Evidence = evidence ?? string.Empty;
        }

        public override string ToString() => $"{VoiceSchema.NameOf(Field)}={Value}";
    }

    /// <summary>
    /// Result of understanding one utterance. Contains only what was said: no scores,
    /// no ground truth and no medical decision.
    /// </summary>
    public sealed class VoiceExtraction
    {
        public List<VoiceFact> Facts = new List<VoiceFact>();

        /// <summary>Fields that were mentioned but are unclear or contradictory. They never score.</summary>
        public List<VoiceField> Ambiguous = new List<VoiceField>();

        /// <summary>Discarded candidates with the reason, for the log.</summary>
        public List<string> Rejected = new List<string>();

        public bool NeedsRepeat => Ambiguous.Count > 0;

        public string ValueOf(VoiceField field) => Facts.FirstOrDefault(f => f.Field == field)?.Value;
    }

    /// <summary>Field names and allowed values of the exchange format between the language model and Unity.</summary>
    public static class VoiceSchema
    {
        public const string Yes = "yes";
        public const string No = "no";
        public const string Over30 = "over_30";
        public const string Under30 = "under_30";
        public const string Over2 = "over_2";
        public const string Under2 = "under_2";

        private static readonly Dictionary<VoiceField, string> Names = new Dictionary<VoiceField, string>
        {
            { VoiceField.Patient, "patient" },
            { VoiceField.Walking, "walking" },
            { VoiceField.Breathing, "breathing" },
            { VoiceField.BreathingAfterAirway, "breathing_after_airway" },
            { VoiceField.RespiratoryRate, "respiratory_rate" },
            { VoiceField.RadialPulse, "radial_pulse" },
            { VoiceField.CapillaryRefill, "capillary_refill" },
            { VoiceField.Consciousness, "consciousness" },
            { VoiceField.Triage, "triage" },
            { VoiceField.Request, "request" },
        };

        public static string NameOf(VoiceField field) => Names[field];

        public static bool TryParseField(string name, out VoiceField field)
        {
            foreach (var pair in Names)
            {
                if (pair.Value != name) continue;
                field = pair.Key;
                return true;
            }
            field = default;
            return false;
        }

        public static bool IsValidValue(VoiceField field, string value)
        {
            switch (field)
            {
                case VoiceField.Patient:
                    return VoiceText.TryNumber(value, out var id) && id >= 1 && id == Math.Floor(id);
                case VoiceField.RespiratoryRate:
                    return value == Over30 || value == Under30 || VoiceText.TryNumber(value, out _);
                case VoiceField.CapillaryRefill:
                    return value == Over2 || value == Under2 || VoiceText.TryNumber(value, out _);
                case VoiceField.Triage:
                    return value == "red" || value == "yellow" || value == "green" || value == "black";
                case VoiceField.Request:
                    return value == Yes;
                default:
                    return value == Yes || value == No;
            }
        }
    }
}
