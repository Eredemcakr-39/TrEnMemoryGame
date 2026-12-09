using UnityEngine;

namespace TrEnMemoryGame.UI
{
    internal sealed class AchievementIconCatalog : ScriptableObject
    {
        [SerializeField] private Sprite[] icons;
        [SerializeField] private Sprite fallbackIcon;
        [SerializeField] private Sprite popupSprite;
        [SerializeField] private Sprite cardSprite;
        [SerializeField] private Sprite pillSprite;

        public Sprite PopupSprite => popupSprite;
        public Sprite CardSprite => cardSprite;
        public Sprite PillSprite => pillSprite;

        public Sprite GetIcon(string achievementId)
        {
            if (icons != null)
            {
                foreach (Sprite icon in icons)
                {
                    if (icon != null && icon.name == achievementId)
                        return icon;
                }
            }

            return fallbackIcon;
        }
    }
}
