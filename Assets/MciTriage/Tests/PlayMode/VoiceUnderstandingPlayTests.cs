using System.Collections;
using System.Diagnostics;
using MciTriage.Core;
using MciTriage.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.TestTools;

namespace MciTriage.Tests
{
    public class VoiceUnderstandingPlayTests
    {
        private GameObject _go;
        private VoiceUnderstanding _voice;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Voice");
            _voice = _go.AddComponent<VoiceUnderstanding>();
        }

        [TearDown]
        public void TearDown() => Object.Destroy(_go);

        [UnityTest]
        public IEnumerator ServerMissing_RulesAnswer()
        {
            _voice.serverUrl = "http://127.0.0.1:1";
            VoiceExtraction result = null;
            yield return _voice.Understand("He is awake but not breathing.", r => result = r);
            Assert.AreEqual("yes", result.ValueOf(VoiceField.Consciousness));
            Assert.AreEqual("no", result.ValueOf(VoiceField.Breathing));
            Assert.IsNotEmpty(_voice.LastFallbackReason);
        }

        /// <summary>Needs Ollama with the model; skipped otherwise.</summary>
        [UnityTest]
        public IEnumerator LocalModel_UnderstandsFreeWording()
        {
            using (var ping = UnityWebRequest.Get(_voice.serverUrl + "/api/version"))
            {
                yield return ping.SendWebRequest();
                if (ping.result != UnityWebRequest.Result.Success) Assert.Ignore("Ollama is not running: " + ping.error);
            }
            _voice.timeoutSeconds = 30; // first call loads the model
            var watch = Stopwatch.StartNew();
            foreach (var said in new[] { "He is chatting with me just fine.", "He opens his eyes and tells me his name." })
            {
                watch.Restart();
                VoiceExtraction result = null;
                yield return _voice.Understand(said, r => result = r);
                UnityEngine.Debug.Log($"[VOICE] live {watch.ElapsedMilliseconds} ms, fallback '{_voice.LastFallbackReason}'");
                Assert.IsEmpty(_voice.LastFallbackReason);
                Assert.AreEqual("yes", result.ValueOf(VoiceField.Consciousness), said);
            }
        }
    }
}
