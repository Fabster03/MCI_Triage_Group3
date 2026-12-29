using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MciTriage.Core;
using UnityEngine;
using Whisper;

namespace MciTriage.Runtime
{
    /// <summary>
    /// Push-to-talk: records the microphone, recognizes the speech locally (Whisper), checks and
    /// scores the statements and asks "Please repeat that." if something was unclear.
    /// Missing information never causes a question.
    /// </summary>
    [RequireComponent(typeof(VoiceUnderstanding), typeof(AudioSource))]
    public class VoiceConversation : MonoBehaviour
    {
        public enum State { Loading, Ready, Listening, Thinking, Failed }

        [Tooltip("Path inside StreamingAssets.")]
        public string whisperModel = "Whisper/ggml-small.en.bin";
        [Tooltip("Empty = default microphone of the system.")]
        public string microphone = "";
        [Tooltip("Recordings with a lower peak are treated as silence.")]
        public float silencePeak = 0.01f;

        private const int MaxSeconds = 30;
        private const float MinSeconds = 0.4f;
        private const float ReleaseDelay = 0.25f; // people let go of the button before the last word ends

        // Helps Whisper to prefer the medical terms ("radial pulse" instead of "radial powers").
        private const string Vocabulary = "Triage report: radial pulse, capillary refill, respiratory rate, airway, red tag, yellow tag, green tag, black tag.";

        private readonly Dictionary<int, VoiceReportScorer> _scorers = new Dictionary<int, VoiceReportScorer>();
        private VoiceUnderstanding _understanding;
        private AudioSource _speaker;
        private AudioClip _repeatClip;
        private WhisperWrapper _whisper;
        private WhisperParams _params;
        private AudioClip _recording;
        private float _startedAt;
        private VoiceContext _context;
        private string _logPath;

        public State Current { get; private set; } = State.Loading;
        public string Error { get; private set; } = string.Empty;

        /// <summary>False: the offline rules answer because the language model is not reachable.</summary>
        public bool LanguageModelReady { get; private set; }
        public string LogPath => _logPath;
        public event Action<VoiceTurn> TurnFinished;

        private string Device => string.IsNullOrEmpty(microphone) ? null : microphone;

        private IEnumerator Start()
        {
            _understanding = GetComponent<VoiceUnderstanding>();
            _speaker = GetComponent<AudioSource>();
            _repeatClip = Resources.Load<AudioClip>("MciTriageVoiceReplies/please_repeat");
            _logPath = Path.Combine(Application.persistentDataPath, "MciTriageLogs", $"{DateTime.Now:yyyyMMdd_HHmmss}_voice.jsonl");

            var path = Path.Combine(Application.streamingAssetsPath, whisperModel);
            if (!File.Exists(path))
            {
                Fail("Speech model missing, see Assets/StreamingAssets/Whisper/README.md");
                yield break;
            }

            var loading = WhisperWrapper.InitFromFileAsync(path);
            yield return _understanding.Warmup(ok => LanguageModelReady = ok);
            while (!loading.IsCompleted) yield return null;
            _whisper = loading.IsFaulted ? null : loading.Result;
            if (_whisper == null)
            {
                Fail("Speech model could not be loaded.");
                yield break;
            }
            _params = WhisperParams.GetDefaultParams();
            _params.Language = "en";
            _params.NoContext = true;
            _params.InitialPrompt = Vocabulary;

            yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
            Current = State.Ready;
        }

        private void Fail(string reason)
        {
            Error = reason;
            Current = State.Failed;
            Debug.LogError("[MCI] Voice: " + reason);
        }

        /// <summary>Button pressed. The patient data of this moment is used for the evaluation.</summary>
        public void BeginTalking(VoiceContext context)
        {
            if (Current != State.Ready) return;
            Error = string.Empty;
            if (Microphone.devices.Length == 0)
            {
                Error = "No microphone found.";
                return;
            }
            _speaker.Stop();
            _recording = Microphone.Start(Device, false, MaxSeconds, WhisperWrapper.WhisperSampleRate);
            if (_recording == null)
            {
                Error = "Microphone could not be started.";
                return;
            }
            _context = context;
            _startedAt = Time.realtimeSinceStartup;
            Current = State.Listening;
        }

        /// <summary>Button released.</summary>
        public void EndTalking()
        {
            if (Current != State.Listening) return;
            Current = State.Thinking;
            StartCoroutine(FinishRecording());
        }

        private void Update()
        {
            if (Current == State.Listening && Time.realtimeSinceStartup - _startedAt > MaxSeconds - 1) EndTalking();
        }

        private void OnDisable()
        {
            if (Current == State.Listening || Current == State.Thinking)
            {
                Microphone.End(Device);
                Current = State.Ready;
            }
        }

        private IEnumerator FinishRecording()
        {
            yield return new WaitForSecondsRealtime(ReleaseDelay);
            int length = Microphone.IsRecording(Device) ? Microphone.GetPosition(Device) : _recording.samples;
            var samples = new float[Mathf.Max(0, length) * _recording.channels];
            if (samples.Length > 0) _recording.GetData(samples, 0); // read before End, as in whisper.unity
            Microphone.End(Device);
            int frequency = _recording.frequency, channels = _recording.channels;
            Destroy(_recording);

            if (samples.Length < MinSeconds * frequency * channels)
            {
                Error = "Too short. Hold the button while you speak.";
                Current = State.Ready;
                yield break;
            }
            // Even a quiet room has some noise. Exact zeros mean that the system blocks the microphone,
            // so asking to repeat would not help.
            if (samples.All(x => x == 0f))
            {
                Error = "The microphone delivers no signal. The system probably blocks it for Unity.";
                Debug.LogWarning("[MCI] Voice: " + Error);
                Current = State.Ready;
                yield break;
            }
            yield return Process(samples, frequency, channels, _context);
        }

        /// <summary>Handles a finished recording. Public so tests can use audio files.</summary>
        public IEnumerator Process(float[] samples, int frequency, int channels, VoiceContext context)
        {
            Current = State.Thinking;
            var turn = new VoiceTurn { PatientNumber = context.PatientNumber };

            if (samples.Max(s => Mathf.Abs(s)) < silencePeak) turn.Problem = "Only silence recorded. Check the microphone and its permission.";
            else
            {
                var listening = _whisper.GetTextAsync(samples, frequency, channels, _params);
                while (!listening.IsCompleted) yield return null;
                if (listening.IsFaulted) Debug.LogException(listening.Exception);
                else turn.Transcript = CleanTranscript(listening.Result?.Result);
                if (turn.Transcript.Length == 0) turn.Problem = "No speech recognized.";
            }

            if (!_scorers.TryGetValue(context.PatientNumber, out var scorer))
                _scorers[context.PatientNumber] = scorer = new VoiceReportScorer();

            if (turn.Transcript.Length > 0)
            {
                yield return _understanding.Understand(turn.Transcript, e => turn.Extraction = e);
                turn.Problem = _understanding.LastFallbackReason;
                LanguageModelReady = turn.Problem.Length == 0;
                turn.Correct = scorer.Add(turn.Transcript, turn.Extraction, context);
            }
            turn.Score = scorer.Score;
            turn.AskedToRepeat = turn.Transcript.Length == 0 || turn.Extraction.NeedsRepeat;
            if (turn.AskedToRepeat && _repeatClip != null) _speaker.PlayOneShot(_repeatClip);

            VoiceLog.Append(_logPath, turn);
            Current = State.Ready;
            TurnFinished?.Invoke(turn);
        }

        public void ResetScores() => _scorers.Clear();

        /// <summary>Whisper describes sounds in brackets, e.g. "[BLANK_AUDIO]" or "(coughing)".</summary>
        public static string CleanTranscript(string text)
        {
            var clean = Regex.Replace(text ?? string.Empty, @"\[[^\]]*\]|\([^)]*\)|\*[^*]*\*", " ");
            clean = Regex.Replace(clean, @"\s+", " ").Trim();
            return Regex.IsMatch(clean, "[A-Za-z0-9]") ? clean : string.Empty;
        }
    }
}
