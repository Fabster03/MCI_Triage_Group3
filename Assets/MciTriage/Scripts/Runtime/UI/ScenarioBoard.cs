using System.Linq;
using MciTriage.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MciTriage.Runtime
{
    /// <summary>
    /// Command board near the start position. Always visible: title, START/FINISH/RESTART and status.
    /// Below, two pages:
    /// <list type="bullet">
    /// <item><b>Setup</b> – briefing, participant ID and run type (user study). Shown before and during a run.</item>
    /// <item><b>Debriefing</b> – graphical results (<see cref="DebriefView"/>). Shown after a run; the
    /// button on the right switches between both pages.</item>
    /// </list>
    /// </summary>
    public class ScenarioBoard : MonoBehaviour
    {
        [SerializeField] private ScenarioController controller;
        [Tooltip("Participant IDs are <prefix><number>, e.g. T01. The next number is remembered between sessions.")]
        [SerializeField] private string participantPrefix = "T";

        private const float Width = 1400;
        private const float Height = 1000;
        private const float PageTop = 220;
        private const string NextNumberKey = "MciTriage.NextParticipantNumber";

        private Text _status;
        private Text _buttonLabel;
        private Text _participantLabel;
        private Text _runTypeLabel;
        private Image _runTypeImage;
        private Text _setupInfo;
        private Button _pageButton;
        private Text _pageButtonLabel;
        private GameObject _setupPage;
        private DebriefView _debrief;
        private int _participantNumber;

        public int ParticipantNumber => _participantNumber;
        public bool IsDebriefShown => _debrief != null && _debrief.gameObject.activeSelf;

        public void Configure(ScenarioController scenarioController) => controller = scenarioController;

        private void Start()
        {
            var canvas = UiKit.CreateWorldCanvas("BoardCanvas", transform, new Vector2(Width, Height), 0.0012f);
            var t = canvas.transform;
            var data = controller.ScenarioAsset;

            UiKit.Panel(t, 0, 0, Width, Height, UiKit.OpaquePanelColor);
            UiKit.Label(t, 40, 25, Width - 80, 70, data != null ? data.displayName : "Scenario", 52, TextAnchor.MiddleLeft, FontStyle.Bold);

            // Control row (always visible).
            var button = UiKit.Button(t, 40, 110, 360, 90, "START", 40, OnButton, new Color(0.15f, 0.45f, 0.75f));
            _buttonLabel = button.GetComponentInChildren<Text>();
            _status = UiKit.Label(t, 430, 110, 620, 90, "", 34, TextAnchor.MiddleLeft, FontStyle.Bold);
            _pageButton = UiKit.Button(t, Width - 340, 110, 300, 90, "", 30, TogglePage);
            _pageButtonLabel = _pageButton.GetComponentInChildren<Text>();
            _pageButton.gameObject.SetActive(false);
            UiKit.Panel(t, 40, PageTop - 10, Width - 80, 2, UiKit.MutedText);

            BuildSetupPage(t, data);
            _debrief = DebriefView.Create(t, 40, PageTop + 10);
            _debrief.gameObject.SetActive(false);

            _participantNumber = Mathf.Max(1, PlayerPrefs.GetInt(NextNumberKey, 1));
            ApplyParticipant();
            ApplyRunType();

            controller.ReportReady += ShowReport;
            controller.onScenarioStarted.AddListener(ShowSetup);
        }

        private void BuildSetupPage(Transform canvas, ScenarioData data)
        {
            _setupPage = new GameObject("Setup", typeof(RectTransform));
            _setupPage.transform.SetParent(canvas, false);
            UiKit.Place((RectTransform)_setupPage.transform, 0, 0, Width, Height);
            var t = _setupPage.transform;

            UiKit.Label(t, 40, PageTop + 10, Width - 80, 130, data != null ? data.briefing : "", 30, TextAnchor.UpperLeft,
                FontStyle.Normal, UiKit.MutedText);

            // Participant row (set by the experimenter before START).
            float y = PageTop + 160;
            UiKit.Label(t, 40, y, 230, 70, "Participant", 32, TextAnchor.MiddleLeft, FontStyle.Normal, UiKit.MutedText);
            UiKit.Button(t, 270, y, 70, 70, "-", 44, () => ChangeParticipant(-1));
            _participantLabel = UiKit.Label(t, 350, y, 160, 70, "", 40, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Button(t, 520, y, 70, 70, "+", 44, () => ChangeParticipant(+1));
            var runType = UiKit.Button(t, 640, y, 330, 70, "", 30, ToggleRunType);
            _runTypeImage = runType.GetComponent<Image>();
            _runTypeLabel = runType.GetComponentInChildren<Text>();

            _setupInfo = UiKit.Label(t, 40, y + 100, Width - 80, Height - (y + 120), "", 24, TextAnchor.UpperLeft,
                FontStyle.Normal, UiKit.MutedText);
        }

        private void OnDestroy()
        {
            if (controller == null) return;
            controller.ReportReady -= ShowReport;
            controller.onScenarioStarted.RemoveListener(ShowSetup);
        }

        private void OnButton()
        {
            if (controller.IsRunning)
            {
                controller.FinishScenario();
            }
            else
            {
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

        // ------------------------------------------------------------------ pages

        private void ShowSetup() => SetPage(debrief: false);

        private void TogglePage() => SetPage(!IsDebriefShown);

        private void SetPage(bool debrief)
        {
            _setupPage.SetActive(!debrief);
            _debrief.gameObject.SetActive(debrief);
            _pageButtonLabel.text = debrief ? "Setup" : "Debriefing";
        }

        private void Update()
        {
            var session = controller.Session;
            _pageButton.gameObject.SetActive(controller.LastReport != null && !controller.IsRunning);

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
                _status.text = $"{session.ParticipantId}: ended ({session.EndReason}) after {UiKit.FormatTime(session.ElapsedSeconds)}";
                _buttonLabel.text = "RESTART";
            }
        }

        private void ShowReport(SessionReport report)
        {
            double limit = controller.Session != null ? controller.Session.Scenario.TimeLimitSeconds : 0;
            _debrief.Show(report, limit, controller.TargetSecondsPerPatient);
            SetPage(debrief: true);

            _setupInfo.text = string.IsNullOrEmpty(controller.LastLogDirectory) ? ""
                : $"Last run ({report.ParticipantId}, {controller.RunType}) saved to:\n{controller.LastLogDirectory}";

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
