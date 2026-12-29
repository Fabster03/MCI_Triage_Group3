#if UNITY_EDITOR
using System.Collections;
using System.IO;
using MciTriage.Core;
using MciTriage.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MciTriage.Tests
{
    /// <summary>Speech recognition to score, with audio files instead of a microphone. Needs the Whisper model file.</summary>
    public class VoiceConversationPlayTests
    {
        private static IEnumerator Load(System.Action<VoiceConversation, VoiceContext> ready)
        {
            // The scene is not part of the build, so it is opened by path.
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Scenes/VoiceTestScene.unity", new LoadSceneParameters(LoadSceneMode.Single));
            var voice = Object.FindFirstObjectByType<VoiceConversation>();
            if (!File.Exists(Path.Combine(Application.streamingAssetsPath, voice.whisperModel))) Assert.Ignore("Whisper model file is missing.");
            while (voice.Current == VoiceConversation.State.Loading) yield return null;
            Assert.AreEqual(VoiceConversation.State.Ready, voice.Current);
            ready(voice, VoiceTestPanel.ContextOf(voice.GetComponent<VoiceTestPanel>().scenario.patients[2], false));
        }

        [UnityTest]
        public IEnumerator Silence_AsksToRepeatWithoutPoints()
        {
            VoiceConversation voice = null; VoiceContext patient = null; VoiceTurn turn = null;
            yield return Load((v, p) => { voice = v; patient = p; });
            voice.TurnFinished += t => turn = t;
            yield return voice.Process(new float[16000], 16000, 1, patient);
            Assert.IsTrue(turn.AskedToRepeat);
            Assert.AreEqual(0, turn.Score.Total);
            Assert.IsTrue(voice.GetComponent<AudioSource>().isPlaying);
        }

        [UnityTest]
        public IEnumerator Speech_IsRecognizedAndLogged()
        {
            VoiceConversation voice = null; VoiceContext patient = null; VoiceTurn turn = null;
            yield return Load((v, p) => { voice = v; patient = p; });
            voice.TurnFinished += t => turn = t;
            var clip = Resources.Load<AudioClip>("MciTriageVoiceReplies/please_repeat");
            var samples = new float[clip.samples * clip.channels];
            clip.GetData(samples, 0);
            yield return voice.Process(samples, clip.frequency, clip.channels, patient);
            StringAssert.Contains("repeat", turn.Transcript.ToLowerInvariant());
            Assert.AreEqual(0, turn.Score.Total);
            StringAssert.Contains(turn.Transcript, File.ReadAllText(voice.LogPath));
            File.Delete(voice.LogPath);
        }
    }
}
#endif
