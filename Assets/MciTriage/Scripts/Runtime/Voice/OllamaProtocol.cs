using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using MciTriage.Core;
using UnityEngine;

namespace MciTriage.Runtime
{
    /// <summary>
    /// Request and response format of the local Ollama server (POST /api/chat). The JSON schema
    /// limits the model to known fields and values; it has no field for points or decisions.
    /// </summary>
    public static class OllamaProtocol
    {
        public const string DefaultModel = "llama3.2:3b";

        private static readonly string[] YesNo = { "yes", "no" };

        public static string BuildRequest(string transcript, string model = DefaultModel) =>
            "{\"model\":" + Quote(model) + ",\"stream\":false,\"keep_alive\":\"10m\",\"format\":" + Schema() +
            ",\"options\":{\"temperature\":0,\"seed\":1,\"num_ctx\":2560,\"num_predict\":400}" +
            ",\"messages\":[{\"role\":\"system\",\"content\":" + Quote(SystemPrompt) +
            "},{\"role\":\"user\",\"content\":" + Quote(transcript) + "}]}";

        /// <summary>Request without a prompt: the server only loads the model.</summary>
        public static string BuildWarmup(string model = DefaultModel) =>
            "{\"model\":" + Quote(model) + ",\"keep_alive\":\"10m\",\"options\":{\"num_ctx\":2560}}";

        /// <summary>Turns the server response into checked facts. Throws <see cref="FormatException"/> if it is unusable.</summary>
        public static VoiceExtraction ParseResponse(string responseJson, string transcript)
        {
            Answer answer;
            try
            {
                var response = JsonUtility.FromJson<ChatResponse>(responseJson);
                answer = JsonUtility.FromJson<Answer>(response.message.content);
            }
            catch (Exception e)
            {
                throw new FormatException("Invalid answer of the language model.", e);
            }
            if (answer?.facts == null || answer.ambiguous == null) throw new FormatException("Incomplete answer of the language model.");
            return VoiceFactValidator.Validate(transcript, answer.facts.Select(f => (f.field, f.value, f.evidence)), answer.ambiguous);
        }

        private static string Schema()
        {
            var fields = ((VoiceField[])Enum.GetValues(typeof(VoiceField))).ToList();
            var facts = fields.Select(f =>
                "{\"type\":\"object\",\"properties\":{\"evidence\":{\"type\":\"string\"},\"field\":{\"type\":\"string\",\"enum\":[" +
                Quote(VoiceSchema.NameOf(f)) + "]},\"value\":" + ValueSchema(f) + "},\"required\":[\"evidence\",\"field\",\"value\"]}");
            return "{\"type\":\"object\",\"properties\":{\"facts\":{\"type\":\"array\",\"maxItems\":10,\"items\":{\"anyOf\":[" +
                   string.Join(",", facts) + "]}},\"ambiguous\":{\"type\":\"array\",\"maxItems\":10,\"items\":" +
                   EnumSchema(fields.Select(VoiceSchema.NameOf)) + "}},\"required\":[\"facts\",\"ambiguous\"]}";
        }

        private static string ValueSchema(VoiceField field)
        {
            switch (field)
            {
                case VoiceField.Patient: return EnumSchema(new[] { "1", "2", "3", "4", "5" });
                case VoiceField.RespiratoryRate: return PatternSchema("^(over_30|under_30|[0-9]{1,2})$");
                case VoiceField.CapillaryRefill: return PatternSchema("^(over_2|under_2|[0-9](\\.[0-9])?)$");
                case VoiceField.Triage: return EnumSchema(new[] { "red", "yellow", "green", "black" });
                default: return EnumSchema(YesNo);
            }
        }

        private static string EnumSchema(IEnumerable<string> values) =>
            "{\"type\":\"string\",\"enum\":[" + string.Join(",", values.Select(Quote)) + "]}";

        private static string PatternSchema(string pattern) => "{\"type\":\"string\",\"pattern\":" + Quote(pattern) + "}";

        private static string Quote(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (var c in s ?? string.Empty)
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c == '\n') sb.Append("\\n");
                else if (c < ' ') sb.Append(' ');
                else sb.Append(c);
            }
            return sb.Append('"').ToString();
        }

        [Serializable]
        private class ChatResponse { public Message message = null; }

        [Serializable]
        private class Message { public string content = null; }

        [Serializable]
        private class Answer { public Fact[] facts = null; public string[] ambiguous = null; }

        [Serializable]
        private class Fact { public string field = null; public string value = null; public string evidence = null; }

        private const string SystemPrompt = @"You extract facts from what a paramedic says about one patient during START triage. Output JSON only.
Use only facts that are explicitly said. Never guess. Most sentences contain only one or two facts.
""evidence"" must be copied word for word from the sentence. Do not rephrase it.

Fields:
- patient: patient number
- walking: yes = can walk, no = cannot walk or cannot stand up
- breathing: yes = breathing, chest rises; no = not breathing, chest does not rise
- breathing_after_airway: ONLY if the airway was opened or repositioned. yes = breathes afterwards, no = still not breathing
- respiratory_rate: breaths per minute as a number, or over_30, or under_30
- radial_pulse: yes = pulse felt, no = pulse missing
- capillary_refill: seconds as a number, or over_2, or under_2
- consciousness: yes = awake, conscious, responsive, talks, answers, follows commands; no = unconscious, does not respond or follow commands
- triage: colour red, yellow, green or black
- request: yes = asks for a stretcher, ambulance, transport or backup

If the speaker is unsure or contradicts themselves, put the field in ""ambiguous"" and not in ""facts"".
Injuries, appearance and surroundings are not in the field list. Never derive a fact from them.
If the sentence contains none of the fields, both lists are empty.

Examples:
""She talks to me but has no pulse."" -> {""facts"":[{""evidence"":""talks to me"",""field"":""consciousness"",""value"":""yes""},{""evidence"":""has no pulse"",""field"":""radial_pulse"",""value"":""no""}],""ambiguous"":[]}
""Patient 2 breathes 20 times per minute."" -> {""facts"":[{""evidence"":""Patient 2"",""field"":""patient"",""value"":""2""},{""evidence"":""breathes"",""field"":""breathing"",""value"":""yes""},{""evidence"":""20 times per minute"",""field"":""respiratory_rate"",""value"":""20""}],""ambiguous"":[]}
""He ignores my instructions and his rate is more than 30."" -> {""facts"":[{""evidence"":""ignores my instructions"",""field"":""consciousness"",""value"":""no""},{""evidence"":""rate is more than 30"",""field"":""respiratory_rate"",""value"":""over_30""}],""ambiguous"":[]}
""I opened the airway, still nothing."" -> {""facts"":[{""evidence"":""still nothing"",""field"":""breathing_after_airway"",""value"":""no""}],""ambiguous"":[]}
""Refill takes 4 seconds, he is unable to stand."" -> {""facts"":[{""evidence"":""4 seconds"",""field"":""capillary_refill"",""value"":""4""},{""evidence"":""unable to stand"",""field"":""walking"",""value"":""no""}],""ambiguous"":[]}
""I am not sure if he can walk."" -> {""facts"":[],""ambiguous"":[""walking""]}
""She has a pulse. No, sorry, there is no pulse."" -> {""facts"":[],""ambiguous"":[""radial_pulse""]}
""Green tag, please bring a stretcher."" -> {""facts"":[{""evidence"":""Green tag"",""field"":""triage"",""value"":""green""},{""evidence"":""please bring a stretcher"",""field"":""request"",""value"":""yes""}],""ambiguous"":[]}
""Is anybody here?"" -> {""facts"":[],""ambiguous"":[]}
""What happened to the bus?"" -> {""facts"":[],""ambiguous"":[]}
""Her arm is broken and she is bleeding."" -> {""facts"":[],""ambiguous"":[]}
""He looks sweaty and pale."" -> {""facts"":[],""ambiguous"":[]}
""Careful, there is smoke and fire."" -> {""facts"":[],""ambiguous"":[]}
""She is trapped under the seat."" -> {""facts"":[],""ambiguous"":[]}
""He is panting heavily."" -> {""facts"":[{""evidence"":""panting"",""field"":""breathing"",""value"":""yes""}],""ambiguous"":[]}
""I tilted her head and now air is flowing."" -> {""facts"":[{""evidence"":""tilted her head and now air is flowing"",""field"":""breathing_after_airway"",""value"":""yes""}],""ambiguous"":[]}
""He is dozing and nothing wakes him."" -> {""facts"":[{""evidence"":""nothing wakes him"",""field"":""consciousness"",""value"":""no""}],""ambiguous"":[]}";
    }
}
