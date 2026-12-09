using TMPro;
using UnityEngine;

namespace TrEnMemoryGame.UI
{
    public sealed class FeedbackSettingsView : MonoBehaviour
    {
        public TextMeshProUGUI soundLabel;
        public TextMeshProUGUI vibrationLabel;
        public TextMeshProUGUI soundPreviewLabel;
        public TextMeshProUGUI musicLabel;

        private void OnEnable()
        {
            if (soundLabel == null) soundLabel = FindLabel("Sound Effects");
            if (vibrationLabel == null) vibrationLabel = FindLabel("Vibration");
            if (soundPreviewLabel == null) soundPreviewLabel = FindLabel("Sound Preview");
            if (musicLabel == null) musicLabel = FindLabel("Background Music");
            Refresh();
        }

        private TextMeshProUGUI FindLabel(string buttonName) =>
            transform.Find(buttonName)?.GetComponentInChildren<TextMeshProUGUI>(true);

        public void ToggleSound()
        {
            GameFeedback.SoundEnabled = !GameFeedback.SoundEnabled;
            if (GameFeedback.SoundEnabled) GameFeedback.Play(GameFeedback.Sound.Match);
            Refresh();
        }

        public void ToggleMusic()
        {
            GameFeedback.MusicEnabled = !GameFeedback.MusicEnabled;
            Refresh();
        }

        public void PreviewSound()
        {
            if (!GameFeedback.SoundEnabled) GameFeedback.SoundEnabled = true;
            GameFeedback.Play(GameFeedback.Sound.Match);
            Refresh();
        }

        public void ToggleVibration()
        {
            GameFeedback.VibrationEnabled = !GameFeedback.VibrationEnabled;
            Refresh();
        }

        private void Refresh()
        {
            bool soundEnabled = GameFeedback.SoundEnabled;
            if (soundLabel != null)
                soundLabel.text = soundEnabled ? "EFEKTLER  AÇIK" : "EFEKTLER  KAPALI";
            if (musicLabel != null)
                musicLabel.text = GameFeedback.MusicEnabled ? "MÜZİK  AÇIK" : "MÜZİK  KAPALI";
            if (vibrationLabel != null)
                vibrationLabel.text = GameFeedback.VibrationEnabled ? "TİTREŞİM  AÇIK" : "TİTREŞİM  KAPALI";
            if (soundPreviewLabel != null)
                soundPreviewLabel.text = soundEnabled ? "SESİ DENE" : "SESİ AÇ VE DENE";
        }
    }
}