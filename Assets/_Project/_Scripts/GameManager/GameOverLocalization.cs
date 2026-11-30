using System;
using UnityEngine;

namespace _Project._Scripts.GameManager
{
    [CreateAssetMenu(menuName = "BoosterHero/UI/Game Over Localization")]
    public sealed class GameOverLocalization : ScriptableObject
    {
        [Serializable]
        public sealed class Copy
        {
            public SystemLanguage language;
            public UnityEngine.TextCore.Text.FontAsset font;
            public string title;
            public string scoreCaption;
            public string description;
            public string seconds;
            public string returnButton;
            public string adButton;
            public string adUnavailable;
            public string adPlaying;
            public string adFailed;
            public string returnFailed;
            public string scoreFormat;
        }

        [SerializeField] private Copy[] translations;

        public Copy Get(SystemLanguage language)
        {
            if (language == SystemLanguage.Chinese) language = SystemLanguage.ChineseSimplified;
            Copy fallback = null;
            if (translations != null)
                foreach (Copy copy in translations)
                {
                    if (copy.language == language) return copy;
                    if (copy.language == SystemLanguage.English) fallback = copy;
                }
            return fallback;
        }
    }
}
