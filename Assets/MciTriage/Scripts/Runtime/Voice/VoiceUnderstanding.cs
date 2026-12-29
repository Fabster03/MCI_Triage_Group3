using System;
using System.Collections;
using System.Text;
using MciTriage.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace MciTriage.Runtime
{
    /// <summary>
    /// Turns a transcript into checked facts. Asks the local language model and falls back to the
    /// offline rules if the server is missing, too slow or answers with something unusable.
    /// </summary>
    public class VoiceUnderstanding : MonoBehaviour
    {
        [Tooltip("Local Ollama server. Nothing is sent to the internet.")]
        public string serverUrl = "http://127.0.0.1:11434";
        public string model = OllamaProtocol.DefaultModel;
        [Tooltip("After this time the offline rules answer instead.")]
        public int timeoutSeconds = 6;

        /// <summary>Why the rules answered the last request; empty if the language model did.</summary>
        public string LastFallbackReason { get; private set; } = string.Empty;

        /// <summary>
        /// Loads the language model and lets it read the long instructions once (the server caches them),
        /// so that the first sentence does not run into the timeout.
        /// </summary>
        public IEnumerator Warmup(Action<bool> done)
        {
            using (var request = Post("/api/chat", OllamaProtocol.BuildRequest("Hello.", model), 60))
            {
                yield return request.SendWebRequest();
                done(request.result == UnityWebRequest.Result.Success);
            }
        }

        private UnityWebRequest Post(string path, string json, int timeout) =>
            new UnityWebRequest(serverUrl + path, UnityWebRequest.kHttpVerbPOST)
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)) { contentType = "application/json" },
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = timeout,
            };

        public IEnumerator Understand(string transcript, Action<VoiceExtraction> done)
        {
            var rules = RuleBasedExtractor.Extract(transcript);
            VoiceExtraction result = null;
            LastFallbackReason = string.Empty;

            using (var request = Post("/api/chat", OllamaProtocol.BuildRequest(transcript, model), timeoutSeconds))
            {
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success) LastFallbackReason = request.error;
                else
                {
                    try
                    {
                        result = VoiceFactValidator.Merge(OllamaProtocol.ParseResponse(request.downloadHandler.text, transcript), rules);
                    }
                    catch (FormatException e)
                    {
                        LastFallbackReason = e.Message;
                    }
                }
            }

            if (result == null) Debug.LogWarning($"[MCI] Voice: offline rules used ({LastFallbackReason}).");
            done(result ?? rules);
        }
    }
}
