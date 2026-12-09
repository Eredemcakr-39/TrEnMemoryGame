using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class GamePauseView : MonoBehaviour
    {
        public Button pauseButton;
        public TextMeshProUGUI message;

        private Slider musicSlider;
        private Slider effectsSlider;
        private TextMeshProUGUI musicValue;
        private TextMeshProUGUI effectsValue;
        private bool audioChanged;

        private void OnEnable()
        {
            if (musicSlider == null) BindAudioControls();
            if (musicSlider == null || effectsSlider == null) return;
            RefreshLevel(musicSlider, musicValue, GameFeedback.MusicLevel);
            RefreshLevel(effectsSlider, effectsValue, GameFeedback.EffectsLevel);
        }

        private void BindAudioControls()
        {
            var controls = transform.Find("Pause Card/Audio Levels");
            if (controls == null) return;

            musicSlider = controls.Find("Music/Slider").GetComponent<Slider>();
            effectsSlider = controls.Find("Effects/Slider").GetComponent<Slider>();
            musicValue = controls.Find("Music/Value").GetComponent<TextMeshProUGUI>();
            effectsValue = controls.Find("Effects/Value").GetComponent<TextMeshProUGUI>();
            musicSlider.onValueChanged.AddListener(level =>
            {
                GameFeedback.SetMusicLevel(level / 100f);
                musicValue.text = $"%{Mathf.RoundToInt(level)}";
                audioChanged = true;
            });
            effectsSlider.onValueChanged.AddListener(level =>
            {
                GameFeedback.SetEffectsLevel(level / 100f);
                effectsValue.text = $"%{Mathf.RoundToInt(level)}";
                audioChanged = true;
            });
        }

        private void OnDisable()
        {
            if (!audioChanged) return;
            PlayerPrefs.Save();
            audioChanged = false;
        }

        private static void RefreshLevel(Slider slider, TextMeshProUGUI label, float level)
        {
            int percent = Mathf.RoundToInt(level * 100);
            slider.SetValueWithoutNotify(percent);
            label.text = $"%{percent}";
        }

        public void Show(bool competitive)
        {
            message.text = competitive
                ? "Rekabetçi modda sayaç işlemeye devam eder."
                : "Kaldığın yerden devam edebilirsin.";
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Hide() => gameObject.SetActive(false);
    }
}