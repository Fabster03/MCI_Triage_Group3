using System.Linq;
using MciTriage.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MciTriage.Runtime
{
    /// <summary>
    /// Command board near the start position: briefing, participant ID and run type (for the
    /// user study), START/FINISH button, timer and – after the run – the results summary
    /// (placeholder for the dashboard).
    /// </summary>
    public class ScenarioBoard : MonoBehaviour
    {
        [SerializeField] private ScenarioController controller;
        [Tooltip("Participant IDs are <prefix><number>, e.g. T01. The next number is remembered between sessions.")]
        [SerializeField] private string participantPrefix = "T";

        private const float Width = 1400;
        private const float Height = 1000;
        private const string NextNumberKey = "MciTriage.NextParticipantNumber";

        private Text _status;
        private Text _results;
        private Text _buttonLabel;
        private Text _participantLabel;
        private Text _runTypeLabel;
        private Image _runTypeImage;
        private int _participantNumber;

        public int ParticipantNumber => _participantNumber;

        public void Configure(ScenarioController scenarioController) => controller = scenarioController;

        private void Start()
        {
            var canvas = UiKit.CreateWorldCanvas("BoardCanvas", transform, new Vector2(Width, Height), 0.0012f);
            var t = canvas.transform;
            var data = controller.ScenarioAsset;

            UiKit.Panel(t, 0, 0, Width, Height, UiKit.PanelColor);
            UiKit.Label(t, 40, 25, Width - 80, 70, data != null ? data.displayName : "Scenario", 52, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Label(t, 40, 105, Width - 80, 130, data != null ? data.briefing : "", 30, TextAnchor.UpperLeft, FontStyle.Normal, UiKit.MutedText);

            // Participant row (set by the experimenter before START).
            UiKit.Label(t, 40, 250, 230, 70, "Participant", 32, TextAnchor.MiddleLeft, FontStyle.Normal, UiKit.MutedText);
            UiKit.Button(t, 270, 250, 70, 70, "-", 44, () => ChangeParticipant(-1));
            _participantLabel = UiKit.Label(t, 350, 250, 160, 70, "", 40, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Button(t, 520, 250, 70, 70, "+", 44, () => ChangeParticipant(+1));
            var runType = UiKit.Button(t, 640, 250, 330, 70, "", 30, ToggleRunType);
            _runTypeImage = runType.GetComponent<Image>();
            _runTypeLabel = runType.GetComponentInChildren<Text>();

            var button = UiKit.Button(t, 40, 345, 360, 90, "START", 40, OnButton, new Color(0.15f, 0.45f, 0.75f));
            _buttonLabel = button.GetComponentInChildren<Text>();
            _status = UiKit.Label(t, 430, 345, Width - 470, 90, "", 36, TextAnchor.MiddleLeft, FontStyle.Bold);

            UiKit.Panel(t, 40, 455, Width - 80, 2, UiKit.MutedText);
            _results = UiKit.Label(t, 40, 470, Width - 80, Height - 495, "", 26, TextAnchor.UpperLeft);

            _participantNumber = Mathf.Max(1, PlayerPrefs.GetInt(NextNumberKey, 1));
            ApplyParticipant();
            ApplyRunType();

            controller.ReportReady += ShowReport;
        }

        private void OnDestroy()
        {
            if (controller != null) controller.ReportReady -= ShowReport;
        }

        private void OnButton()
        {
            if (controller.IsRunning)
            {
                controller.FinishScenario();
            }
            else
            {
                _results.text = "";
                ApplyParticipant();
                controller.StartScenario();
            }
        }

        private void ChangeParticipant(int delta)
        {
            if (controller.IsRunning) return;
            _participantNumber = Mathf.Clamp(_participantNumber + delta, 1, 999);
            ApplyParticipant();
        }

        private void ToggleRunType()
        {
            if (controller.IsRunning) return;
            controller.IsPracticeRun = !controller.IsPracticeRun;
            ApplyRunType();
        }

        private void ApplyParticipant()
        {
            controller.ParticipantId = $"{participantPrefix}{_participantNumber:00}";
            _participantLabel.text = controller.ParticipantId;
        }

        private void ApplyRunType()
        {
            _runTypeLabel.text = controller.IsPracticeRun ? "PRACTICE run" : "TEST run";
            _runTypeImage.color = controller.IsPracticeRun ? new Color(0.55f, 0.42f, 0.12f) : UiKit.ButtonColor;
        }

        private void Update()
        {
            var session = controller.Session;
            if (session == null)
            {
                _status.text = "Read the briefing, then press START.";
                _buttonLabel.text = "START";
                return;
            }

            int triaged = session.Scenario.Patients.Count(p => session.GetAssignedCategory(p.Id) != TriageCategory.None);
            if (session.IsRunning)
            {
                _status.text = $"Time left {UiKit.FormatTime(session.RemainingSeconds)}   |   tagged {triaged}/{session.Scenario.Patients.Count}";
                _buttonLabel.text = "FINISH";
            }
            else
            {
                _status.text = $"Ended ({session.EndReason}) after {UiKit.FormatTime(session.ElapsedSeconds)}";
                _buttonLabel.text = "RESTART";
            }
        }

        private void ShowReport(SessionReport report)
        {
            var text = report.ToSummaryText();
            if (!string.IsNullOrEmpty(controller.LastLogDirectory)) text += $"\nLogs: {controller.LastLogDirectory}";
            _results.text = text;

            // After a test run the next participant is suggested; practice runs keep the ID.
            if (!controller.IsPracticeRun)
            {
                PlayerPrefs.SetInt(NextNumberKey, _participantNumber + 1);
                PlayerPrefs.Save();
                _participantNumber++;
                ApplyParticipant();
            }
        }
    }
}
