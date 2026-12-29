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
        public IEnumerator SceneSounds_AndPatientSounds_FollowTheFindings()
        {
            var sceneAudio = Object.FindFirstObjectByType<SceneAudio>();
            Assert.IsNotNull(sceneAudio, "SceneAudio is added by ScenarioController.");
            Assert.IsNotNull(sceneAudio.Ambience.clip);
            Assert.IsTrue(sceneAudio.Ambience.loop);
            Assert.IsNotNull(sceneAudio.SirenSource.clip);
            Assert.IsNotNull(sceneAudio.HissSource, "car hiss needs the 'Vehicles' group");

            // Breathing: P03 fast (36/min), P05 and P04 silent before any intervention.
            Assert.AreEqual(60f / 36f, AudioOf("P03").BreathSource.clip.length, 0.01f);
            Assert.IsNull(AudioOf("P05").BreathSource.clip);
            Assert.IsNull(AudioOf("P04").BreathSource.clip);

            // Voices: only conscious patients have lines.
            foreach (var id in new[] { "P01", "P02", "P03" }) Assert.Greater(AudioOf(id).VoiceLines.Count, 0, id);
            foreach (var id in new[] { "P04", "P05" }) Assert.IsFalse(AudioOf(id).CanSpeak, id);

            // Opening P04's airway starts (snoring) breathing at 8/min.
            FindButton("START").onClick.Invoke();
            yield return null;
            var p04 = Object.FindObjectsByType<PatientAvatar>(FindObjectsSortMode.None).Single(a => a.PatientId == "P04");
            var animator = p04.GetComponentInChildren<Animator>();
            var skin = p04.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name.StartsWith("p04")).material;
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(0f, animator.speed, "P04 lies still while not breathing.");
            Assert.Less(skin.color.r, 0.6f, "Bluish skin while not breathing.");
            p04.OpenPanel();
            yield return null;
            FindButton("Open airway").onClick.Invoke();
            yield return null;
            yield return null;
            var clip = AudioOf("P04").BreathSource.clip;
            Assert.IsNotNull(clip);
            StringAssert.Contains("snore", clip.name);
            Assert.AreEqual(60f / 8f, clip.length, 0.01f);

            // ... the animation runs and the skin gets its normal colour back.
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(1f, animator.speed);
            Assert.Greater(skin.color.r, 0.95f, "Normal skin colour once breathing.");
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
