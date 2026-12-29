using System.Collections;
using System.IO;
using System.Linq;
using MciTriage.Core;
using MciTriage.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MciTriage.Tests
{
    /// <summary>Sound (SLR-04) and user-study features in MainScene.</summary>
    public class SoundAndUserTestTests
    {
        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            LogAssert.ignoreFailingMessages = true; // no XR headset in batch mode
            yield return SceneManager.LoadSceneAsync("MainScene");
            yield return null;
            yield return null;
        }

        private static Button FindButton(string label)
        {
            var button = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .FirstOrDefault(b => b.GetComponentInChildren<Text>()?.text == label);
            Assert.IsNotNull(button, $"Button '{label}' not found.");
            return button;
        }

        private static PatientAudio AudioOf(string id) =>
            Object.FindObjectsByType<PatientAvatar>(FindObjectsSortMode.None).Single(a => a.PatientId == id).GetComponent<PatientAudio>();

        [UnityTest]
        public IEnumerator SceneSounds_AndVoices_AndP04BreathesAfterOpeningTheAirway()
        {
            var sceneAudio = Object.FindFirstObjectByType<SceneAudio>();
            Assert.IsNotNull(sceneAudio, "SceneAudio is added by ScenarioController.");
            Assert.IsNotNull(sceneAudio.Ambience.clip);
            Assert.IsTrue(sceneAudio.Ambience.loop);
            Assert.IsNotNull(sceneAudio.SirenSource.clip);
            Assert.IsTrue(sceneAudio.SirenSource.loop);
            Assert.AreEqual(0f, sceneAudio.SirenSource.volume, "No siren before START.");

            // Voices: only conscious patients have lines.
            foreach (var id in new[] { "P01", "P02", "P03" }) Assert.Greater(AudioOf(id).VoiceLines.Count, 0, id);
            foreach (var id in new[] { "P04", "P05" }) Assert.IsFalse(AudioOf(id).CanSpeak, id);

            // P04 only breathes once the airway is open.
            FindButton("START").onClick.Invoke();
            yield return null;
            var p04 = Object.FindObjectsByType<PatientAvatar>(FindObjectsSortMode.None).Single(a => a.PatientId == "P04");
            var animator = p04.GetComponentInChildren<Animator>();
            var skin = p04.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name.StartsWith("p04")).material;
            yield return new WaitForSeconds(3f);
            float siren = sceneAudio.SirenSource.volume;
            Assert.Greater(siren, 0f, "Siren runs from START on.");
            Assert.AreEqual(0f, animator.speed, "P04 lies still while not breathing.");
            Assert.Less(skin.color.r, 0.6f, "Bluish skin while not breathing.");
            p04.OpenPanel();
            yield return null;
            FindButton("Open airway").onClick.Invoke();
            yield return null;

            // ... the animation runs and the skin gets its normal colour back.
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(siren, sceneAudio.SirenSource.volume, "Siren stays at the same volume.");
            Assert.AreEqual(1f, animator.speed);
            Assert.Greater(skin.color.r, 0.95f, "Normal skin colour once breathing.");
        }

        private static IEnumerator WaitForLine(string patientId, string clipName, float timeout)
        {
            var voice = AudioOf(patientId).VoiceSource;
            float end = Time.time + timeout;
            while (Time.time < end && (voice.clip == null || voice.clip.name != clipName)) yield return null;
            Assert.AreEqual(clipName, voice.clip != null ? voice.clip.name : "silent");
        }

        [UnityTest]
        public IEnumerator VoiceLines_CallThenExamineThenTagged()
        {
            yield return new WaitForSeconds(3f); // waiting on the board must not make everybody call at once
            Assert.IsNull(AudioOf("P01").VoiceSource.clip, "Nobody calls before START.");
            FindButton("START").onClick.Invoke();

            // The patients begin one after the other with line 1.
            yield return WaitForLine("P01", "P01_01", 4f);
            Assert.IsNull(AudioOf("P02").VoiceSource.clip, "P02 begins later than P01.");
            yield return WaitForLine("P02", "P02_01", 5f);
            Assert.IsNull(AudioOf("P03").VoiceSource.clip, "P03 begins later than P02.");
            yield return WaitForLine("P03", "P03_01", 5f);

            // Walking up to P01 changes nothing, clicking "Examine" makes him say line 2.
            var cam = SceneCamera.Get().transform;
            var p01 = AudioOf("P01").transform.position;
            cam.GetComponentInParent<HeadCollision>().transform.position += new Vector3(p01.x - 0.5f - cam.position.x, 0f, p01.z + 1.2f - cam.position.z);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual("P01_01", AudioOf("P01").VoiceSource.clip.name);
            AudioOf("P01").GetComponent<PatientAvatar>().OpenPanel();
            Assert.AreEqual("P01_02", AudioOf("P01").VoiceSource.clip.name);
            Assert.AreEqual("P02_01", AudioOf("P02").VoiceSource.clip.name);

            // Tagged: line 3.
            Object.FindFirstObjectByType<ScenarioController>().AssignTriage("P01", TriageCategory.Minor);
            yield return WaitForLine("P01", "P01_03", 9f);

            // P02 only says that she cannot stand up when she is asked to walk.
            AudioOf("P02").GetComponent<PatientAvatar>().OpenPanel();
            yield return null;
            Assert.AreEqual("P02_02", AudioOf("P02").VoiceSource.clip.name);
            FindButton("Ask to walk").onClick.Invoke();
            Assert.AreEqual("P02_04", AudioOf("P02").VoiceSource.clip.name);
        }

        [UnityTest]
        public IEnumerator ParticipantId_RunType_AndSummaryCsv()
        {
            var controller = Object.FindFirstObjectByType<ScenarioController>();
            var board = Object.FindFirstObjectByType<ScenarioBoard>();
            int number = board.ParticipantNumber;

            FindButton("+").onClick.Invoke();
            Assert.AreEqual($"T{number + 1:00}", controller.ParticipantId);
            FindButton("-").onClick.Invoke();
            Assert.AreEqual($"T{number:00}", controller.ParticipantId);

            // Practice run: marked in the logs, keeps the participant number.
            FindButton("TEST run").onClick.Invoke();
            Assert.IsTrue(controller.IsPracticeRun);
            FindButton("START").onClick.Invoke();
            yield return null;
            Assert.AreEqual(controller.ParticipantId, controller.Session.ParticipantId);
            FindButton("FINISH").onClick.Invoke();
            yield return null;

            Assert.AreEqual(number, board.ParticipantNumber, "practice runs do not advance the participant");
            var summary = Path.Combine(controller.LastLogDirectory, ScenarioController.SummaryFileName);
            Assert.IsTrue(File.Exists(summary));
            var lines = File.ReadAllLines(summary);
            Assert.AreEqual(SessionSummaryCsv.Header, lines[0]);
            StringAssert.Contains($",T{number:00},practice,", lines.Last());

            controller.IsPracticeRun = false; // leave the default for other tests
        }
    }
}
