using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class FeedbackSettingsView : MonoBehaviour
    {
        public TextMeshProUGUI soundLabel;
        public TextMeshProUGUI vibrationLabel;
        public TextMeshProUGUI soundPreviewLabel;
        public TextMeshProUGUI musicLabel;
        [SerializeField] private Image soundFace;
        [SerializeField] private Image vibrationFace;
        [SerializeField] private Image musicFace;

        private static readonly Color EnabledFace = new Color32(149, 255, 244, 255);
        private static readonly Color DisabledFace = new Color32(125, 148, 173, 255);
        private static readonly Color EnabledLabel = new Color32(185, 255, 236, 255);
        private static readonly Color DisabledLabel = new Color32(215, 227, 239, 255);

        private void OnEnable() => Refresh();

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
            RefreshToggle(soundFace, soundLabel, soundEnabled);
            RefreshToggle(musicFace, musicLabel, GameFeedback.MusicEnabled);
            RefreshToggle(vibrationFace, vibrationLabel, GameFeedback.VibrationEnabled);
            if (soundPreviewLabel != null) soundPreviewLabel.text = soundEnabled ? "" : "SESİ AÇAR";
        }

        private static void RefreshToggle(Image face, TextMeshProUGUI label, bool enabled)
        {
            if (face != null) face.color = enabled ? EnabledFace : DisabledFace;
            if (label == null) return;
            label.text = enabled ? "AÇIK" : "KAPALI";
            label.color = enabled ? EnabledLabel : DisabledLabel;
        }
    }
}

