using UnityEngine;
using UnityEngine.UI;

namespace MciTriage.Runtime
{
    public class CommunicationUI:MonoBehaviour
    {
        [Header("References")]
        public CommunicationScorer scorer;
        public InputField messageInput;
        public Button sendButton;
        public Text feedbackText;
        public Text scoreText;

        private float scenarioStartTime;
        private void Start()
        {
            scenarioStartTime = Time.time;
            sendButton.onClick.AddListener(OnSendClicked);
        }

        private void OnSendClicked()
        {
            string message = messageInput.text;
            float timeTaken = Time.time - scenarioStartTime;

           CommunicationResult result = scorer.Evaluate(message, timeTaken);

            // Show feedback
            feedbackText.text = result.feedback;
            scoreText.text = $"Score: {result.total}/10";

            // Log for analysis
            Debug.Log($"[COMM] {result}");

            // Clear input for next message
            messageInput.text = "";
        }
    }
}


