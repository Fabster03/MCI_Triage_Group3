using System.Collections.Generic;
using System.Linq;
using MciTriage.Core;
using UnityEngine;

namespace MciTriage.Runtime
{
    /// <summary>
    /// Voice lines of one conscious patient (follows commands and breathing) while the scenario runs:
    /// line 1 until the trainee clicks "Examine", line 2 from then on, line 3 once the patient has a triage tag,
    /// line 4 when asked to walk but unable to.
    /// Added by <see cref="PatientAvatar"/>. Clips are loaded from
    /// <c>Resources/MciTriageVoices/&lt;PatientId&gt;/</c>, so recordings can be swapped by replacing the files.
    /// </summary>
    public class PatientAudio : MonoBehaviour
    {
        public const string VoiceResourceFolder = "MciTriageVoices";

        private PatientAvatar _avatar;
        private AudioSource _voice;
        private AudioClip[] _voiceLines;
        private float _nextCall = -1f; // seconds since START, -1 = not started
        private bool _examined;        // the trainee clicked "Examine"
        private bool _tagged;          // the patient has a triage tag

        public AudioSource VoiceSource => _voice;
        public IReadOnlyList<AudioClip> VoiceLines => _voiceLines;

        /// <summary>True when the patient is currently allowed to call out.</summary>
        public bool CanSpeak { get; private set; }

        public void Init(PatientAvatar avatar)
        {
            _avatar = avatar;

            _voice = SceneAudio.CreateSource("Voice", transform, null, 1f, spatial: true, loop: false);
            _voice.rolloffMode = AudioRolloffMode.Logarithmic;
            _voice.minDistance = 3f; // calls for help carry through the tunnel
            _voice.maxDistance = 30f;

            // Sorted by name, so <PatientId>_01 is line 1, _02 is line 2 and _03 is line 3.
            _voiceLines = Resources.LoadAll<AudioClip>($"{VoiceResourceFolder}/{avatar.PatientId}").OrderBy(c => c.name).ToArray();
        }

        private void Update()
        {
            if (_avatar == null) return;
            var session = _avatar.Controller != null ? _avatar.Controller.Session : null;
            var findings = session != null ? session.GetCurrentFindings(_avatar.PatientId) : _avatar.Patient.initialFindings.ToFindings();

            // The voice comes from the head (lying patients are low, standing ones high).
            float height = findings.CanWalk ? 1.5f : 0.3f;
            _voice.transform.position = transform.position + Vector3.up * height;

            UpdateVoice(session, findings);
        }

        /// <summary>Line 2: the trainee clicked "Examine". Called by <see cref="PatientAvatar"/>.</summary>
        public void AnswerExamine()
        {
            if (_nextCall < 0f || _tagged) return; // before START, or already tagged
            _examined = true;
            Say(1);
        }

        /// <summary>
        /// Line 4 (only P02 has one): the patient was asked to walk but cannot. Called by <see cref="PatientPanel"/>.
        /// </summary>
        public void AnswerCannotWalk()
        {
            if (_voiceLines.Length >= 4) Say(3);
        }

        private void UpdateVoice(ScenarioSession session, PatientFindings findings)
        {
            CanSpeak = findings.FollowsCommands && findings.IsBreathing && _voiceLines.Length > 0;
            if (session == null || !session.IsRunning)
            {
                _nextCall = -1f; // wait for START
                _examined = _tagged = false;
                return;
            }

            // Seconds since START. The patients begin one after the other: P01 after 2 s, P02 after 5 s, P03 after 8 s.
            float now = (float)session.ElapsedSeconds;
            if (_nextCall < 0f)
            {
                int index = session.Scenario.Patients.ToList().FindIndex(p => p.Id == _avatar.PatientId);
                _nextCall = 2f + 3f * index;
            }

            bool tagged = session.GetAssignedCategory(_avatar.PatientId) != TriageCategory.None;
            if (tagged && !_tagged) _nextCall = now + 1f; // react when the trainee attaches a tag
            _tagged = tagged;

            if (_voice.isPlaying || now < _nextCall) return;
            Say(_tagged ? 2 : _examined ? 1 : 0);
        }

        /// <summary>Plays a line (counted from 0) right away and sets the time of the next call.</summary>
        private void Say(int line)
        {
            if (!CanSpeak) return;
            _voice.clip = _voiceLines[Mathf.Min(line, _voiceLines.Length - 1)];
            _voice.Play();

            // Tagged patients calm down a bit and call less often.
            float pause = Random.Range(15f, 30f);
            _nextCall = (float)_avatar.Controller.Session.ElapsedSeconds + _voice.clip.length + (_tagged ? pause * 2f : pause);
        }
    }
}
