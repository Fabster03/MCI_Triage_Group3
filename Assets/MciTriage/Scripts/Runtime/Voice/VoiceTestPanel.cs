using System.Linq;
using MciTriage.Core;
using UnityEngine;

namespace MciTriage.Runtime
{
    /// <summary>Desktop panel to try out the voice communication without headset (VoiceTestScene). Not part of the game.</summary>
    [RequireComponent(typeof(VoiceConversation))]
    public class VoiceTestPanel : MonoBehaviour
    {
        public ScenarioData scenario;

        private VoiceConversation _voice;
        private VoiceTurn _last;
        private int _patient;
        private bool _airwayOpened;
        private Vector2 _scroll;

        private void Awake()
        {
            _voice = GetComponent<VoiceConversation>();
            _voice.TurnFinished += t => _last = t;
        }

        public static VoiceContext ContextOf(PatientData patient, bool airwayOpened) => new VoiceContext
        {
            PatientNumber = int.Parse(new string(patient.patientId.Where(char.IsDigit).ToArray())),
            Findings = patient.initialFindings.ToFindings(),
            AirwayOpened = airwayOpened,
            Reference = patient.InitialReference.Category,
        };

        private void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            GUI.skin.label.wordWrap = true;
            GUI.skin.label.fontSize = GUI.skin.button.fontSize = GUI.skin.toggle.fontSize = 16;

            var e = Event.current;
            if (e.keyCode == KeyCode.Space && e.type == EventType.KeyDown) { Talk(); e.Use(); }
            else if (e.keyCode == KeyCode.Space && e.type == EventType.KeyUp) { _voice.EndTalking(); e.Use(); }

            GUILayout.BeginArea(new Rect(20, 15, Screen.width / scale - 40, Screen.height / scale - 30));
            _scroll = GUILayout.BeginScrollView(_scroll);

            bool idle = _voice.Current == VoiceConversation.State.Ready;
            GUI.enabled = idle;
            var ids = scenario.patients.Select(p => p.patientId).ToArray();
            int chosen = GUILayout.Toolbar(_patient, ids, GUILayout.Height(34));
            if (chosen != _patient) { _patient = chosen; _airwayOpened = false; _last = null; }
            GUILayout.BeginHorizontal();
            _airwayOpened = GUILayout.Toggle(_airwayOpened, " Airway was opened");
            if (GUILayout.Button("Reset points", GUILayout.Width(150))) { _voice.ResetScores(); _last = null; }
            GUILayout.EndHorizontal();
            GUI.enabled = true;

            GUILayout.Space(8);
            GUILayout.Label("Truth: " + Truth());
            GUILayout.Space(8);
            GUILayout.Label($"<b><size=22>{Status()}</size></b>", Rich());
            if (_voice.Error.Length > 0) GUILayout.Label($"<color=orange>{_voice.Error}</color>", Rich());
            GUILayout.Label(_voice.LanguageModelReady ? "Understanding: language model" : "Understanding: offline rules (language model too slow or not reachable)");
            if (_last != null) ShowTurn(_last);

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void Talk() => _voice.BeginTalking(ContextOf(scenario.patients[_patient], _airwayOpened));

        private string Status()
        {
            switch (_voice.Current)
            {
                case VoiceConversation.State.Loading: return "Loading speech models ...";
                case VoiceConversation.State.Listening: return "Listening ... release SPACE when done";
                case VoiceConversation.State.Thinking: return "Thinking ...";
                case VoiceConversation.State.Failed: return "Not available";
                default: return "Hold SPACE and speak English";
            }
        }

        private string Truth()
        {
            var p = scenario.patients[_patient];
            var f = p.initialFindings;
            string YesNo(bool b) => b ? "yes" : "no";
            return $"walks {YesNo(f.canWalk)}, breathing {YesNo(f.isBreathing)}, after opening airway {YesNo(f.isBreathing || f.breathesAfterAirwayRepositioning)}, " +
                   $"rate {f.respiratoryRate}, radial pulse {YesNo(f.hasRadialPulse)}, refill {f.capillaryRefillSeconds:0.#} s, " +
                   $"follows commands {YesNo(f.followsCommands)}, category {p.InitialReference.Category.ColorName()}";
        }

        private static GUIStyle Rich() => new GUIStyle(GUI.skin.label) { richText = true };

        private static void ShowTurn(VoiceTurn t)
        {
            GUILayout.Space(10);
            GUILayout.Label("Heard: " + (t.Transcript.Length > 0 ? t.Transcript : "-"));
            foreach (var f in t.Extraction.Facts)
            {
                bool counted = t.Correct.TryGetValue(f.Field, out var ok);
                string verdict = !counted ? "<color=grey>not counted</color>" : ok ? "<color=lime>correct</color>" : "<color=red>wrong</color>";
                GUILayout.Label($"  {VoiceSchema.NameOf(f.Field)} = {f.Value}   {verdict}   \"{f.Evidence}\"", Rich());
            }
            foreach (var u in t.Extraction.Ambiguous) GUILayout.Label($"  <color=orange>{VoiceSchema.NameOf(u)}: unclear</color>", Rich());
            if (t.Transcript.Length > 0 && t.Extraction.Facts.Count + t.Extraction.Ambiguous.Count == 0) GUILayout.Label("  no findings in this sentence");
            if (t.AskedToRepeat) GUILayout.Label("<color=orange>Computer: \"Please repeat that.\"</color>", Rich());
            if (t.Problem.Length > 0) GUILayout.Label("Note: " + t.Problem);
            GUILayout.Label($"<b>Points for this patient: {t.Score}</b>", Rich());
        }
    }
}
