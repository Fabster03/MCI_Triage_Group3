using System.Collections.Generic;
using MciTriage.Core;
using UnityEngine;

namespace MciTriage.Runtime
{
    /// <summary>
    /// Sounds of one patient, driven by the current findings (added by <see cref="PatientAvatar"/>):
    /// <list type="bullet">
    /// <item>Breathing loop at the current respiratory rate, only audible up close (kneel down to listen).
    /// Silent when not breathing; snoring after the airway has been opened.</item>
    /// <item>Voice lines of conscious patients (follows commands and breathing), played at random intervals
    /// while the scenario runs. Clips are loaded from <c>Resources/MciTriageVoices/&lt;PatientId&gt;/</c>,
    /// so recordings can be swapped by replacing the files.</item>
    /// </list>
    /// </summary>
    public class PatientAudio : MonoBehaviour
    {
        public const string VoiceResourceFolder = "MciTriageVoices";

        private static readonly Dictionary<(int, bool), AudioClip> BreathCache = new Dictionary<(int, bool), AudioClip>();

        private PatientAvatar _avatar;
        private AudioSource _breath, _voice;
        private AudioClip[] _voiceLines;
        private (int rate, bool snoring) _currentBreath = (-1, false);
        private float _nextVoiceTime;
        private int _lastLine = -1;
        private System.Random _rng;

        public AudioSource BreathSource => _breath;
        public AudioSource VoiceSource => _voice;
        public IReadOnlyList<AudioClip> VoiceLines => _voiceLines;

        /// <summary>True when the patient is currently allowed to call out.</summary>
        public bool CanSpeak { get; private set; }

        public void Init(PatientAvatar avatar)
        {
            _avatar = avatar;
            _rng = new System.Random(avatar.PatientId.GetHashCode());

            _breath = SceneAudio.CreateSource("Breath", transform, null, 1f, spatial: true, loop: true);
            _breath.minDistance = 0.6f;
            _breath.maxDistance = 4f; // audible once you stand next to the patient, clearest when kneeling

            _voice = SceneAudio.CreateSource("Voice", transform, null, 1f, spatial: true, loop: false);
            _voice.rolloffMode = AudioRolloffMode.Logarithmic;
            _voice.minDistance = 3f; // calls for help carry through the tunnel
            _voice.maxDistance = 30f;

            _voiceLines = Resources.LoadAll<AudioClip>($"{VoiceResourceFolder}/{avatar.PatientId}");
            _nextVoiceTime = Time.time + 2f + (float)_rng.NextDouble() * 4f;
        }

        private void Update()
        {
            if (_avatar == null) return;
            var session = _avatar.Controller != null ? _avatar.Controller.Session : null;
            var findings = session != null ? session.GetCurrentFindings(_avatar.PatientId) : _avatar.Patient.initialFindings.ToFindings();
            bool airwayOpened = session != null && session.IsAirwayOpened(_avatar.PatientId);
            bool assisted = !findings.IsBreathing && airwayOpened && findings.BreathesAfterAirwayRepositioning;
            bool breathing = findings.IsBreathing || assisted;

            // Sources follow the chest / head (lying patients are low, standing ones high).
            float height = findings.CanWalk ? 1.5f : 0.3f;
            _breath.transform.position = transform.position + Vector3.up * height;
            _voice.transform.position = _breath.transform.position;

            UpdateBreath(breathing ? findings.RespiratoryRate : 0, assisted);
            UpdateVoice(session, findings, breathing);
        }

        private void UpdateBreath(int rate, bool snoring)
        {
            if (_currentBreath == (rate, snoring)) return;
            _currentBreath = (rate, snoring);

            if (rate <= 0)
            {
                _breath.Stop();
                _breath.clip = null;
                return;
            }
            _breath.clip = GetBreathClip(rate, snoring);
            _breath.Play();
        }

        public static AudioClip GetBreathClip(int rate, bool snoring)
        {
            if (!BreathCache.TryGetValue((rate, snoring), out var clip) || clip == null)
            {
                clip = ProceduralAudio.ToClip($"Breath_{rate}{(snoring ? "_snore" : "")}", ProceduralAudio.BreathCycle(rate, snoring));
                BreathCache[(rate, snoring)] = clip;
            }
            return clip;
        }

        private void UpdateVoice(ScenarioSession session, PatientFindings findings, bool breathing)
        {
            CanSpeak = findings.FollowsCommands && breathing && _voiceLines.Length > 0;
            bool running = session != null && session.IsRunning;
            if (!CanSpeak || !running || _voice.isPlaying || Time.time < _nextVoiceTime) return;

            int line = _rng.Next(_voiceLines.Length);
            if (_voiceLines.Length > 1 && line == _lastLine) line = (line + 1) % _voiceLines.Length;
            _lastLine = line;
            _voice.clip = _voiceLines[line];
            _voice.Play();

            // Tagged patients calm down a bit and call less often.
            bool tagged = session.GetAssignedCategory(_avatar.PatientId) != TriageCategory.None;
            float pause = 7f + (float)_rng.NextDouble() * 7f;
            _nextVoiceTime = Time.time + _voiceLines[line].length + (tagged ? pause * 2f : pause);
        }
    }
}
