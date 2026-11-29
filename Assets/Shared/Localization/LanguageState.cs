using System;
using InkStone.Global.Contracts.Localization;

namespace InkStone.Shared
{
    public static class LanguageState
    {
        public static GameLanguage Current { get; private set; } = GameLanguage.ChineseSimplified;
        public static event Action<GameLanguage> Changed;

        public static void Set(GameLanguage language)
        {
            if (!Enum.IsDefined(typeof(GameLanguage), language))
                language = GameLanguage.ChineseSimplified;
            if (Current == language) return;
            Current = language;
            Changed?.Invoke(language);
        }
    }
}
