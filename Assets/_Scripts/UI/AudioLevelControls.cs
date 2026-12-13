using UnityEngine;
using UnityEngine.UI;

namespace TrEnMemoryGame.UI
{
    public sealed class AudioLevelControls : MonoBehaviour
    {
        [SerializeField] private Slider music;
        [SerializeField] private Slider effects;

        private void OnEnable()
        {
            music.onValueChanged.AddListener(GameFeedback.SetMusicLevel);
            effects.onValueChanged.AddListener(GameFeedback.SetEffectsLevel);
            GameFeedback.AudioSettingsChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            music.onValueChanged.RemoveListener(GameFeedback.SetMusicLevel);
            effects.onValueChanged.RemoveListener(GameFeedback.SetEffectsLevel);
            GameFeedback.AudioSettingsChanged -= Refresh;
            PlayerPrefs.Save();
        }

        private void Refresh()
        {
            music.SetValueWithoutNotify(GameFeedback.MusicLevel);
            effects.SetValueWithoutNotify(GameFeedback.EffectsLevel);
        }
    }
}
