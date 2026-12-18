using UnityEngine;
using UnityEngine.UI;

namespace MciTriage.Runtime
{
    public class CommunicationUI : MonoBehaviour
    {
        [Header("References")]
        public CommunicationScorer scorer;
        public InputField messageInput;
        public Button sendButton;
        public Text feedbackText;
        [Tooltip("Optional. If empty, the score is shown in front of the feedback text.")]
        public Text scoreText;

        private float scenarioStartTime;

        private void Start()
        {
            scenarioStartTime = Time.time;
            sendButton.onClick.AddListener(OnSendClicked);
        }

        private void OnDestroy()
        {
            if (sendButton != null) sendButton.onClick.RemoveListener(OnSendClicked);
        }

        private void OnSendClicked()
        {
            string message = messageInput.text;
            float timeTaken = Time.time - scenarioStartTime;

            CommunicationResult result = scorer.Evaluate(message, timeTaken);

            string score = $"Score: {result.total}/10";
            if (scoreText != null && scoreText != feedbackText)
            {
                scoreText.text = score;
                feedbackText.text = result.feedback;
            }
            else
            {
                feedbackText.text = $"{score}\n{result.feedback}";
            }

            Debug.Log($"[COMM] {result}");

            messageInput.text = "";
        }
    }
}
