using System;
using Chhalawa.Core;
using UnityEngine;

namespace Chhalawa.Platform
{
    /// <summary>
    /// Offline device-locale detection (GDD 14.1). No network, no download, one lookup table.
    /// A Hindi device opens in Hindi; everything else opens in English.
    /// </summary>
    public static class LocaleAutoDetect
    {
        static readonly string[] HindiTags = { "hi", "hi-IN", "hi_in" };

        public static bool IsHindiDevice()
        {
            if (Application.systemLanguage == SystemLanguage.Hindi) return true;

            string iso = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            foreach (var tag in HindiTags)
                if (string.Equals(tag, iso, StringComparison.OrdinalIgnoreCase)) return true;

            return false;
        }

        /// <summary>Pure resolver, unit-testable without a device.</summary>
        public static void Resolve(bool isHindiDevice, GameSettings settings)
        {
            if (settings == null) return;

            settings.Voice = isHindiDevice ? VoiceLanguage.Hindi : VoiceLanguage.English;
            settings.Subtitles = isHindiDevice ? SubtitleLanguage.Hindi : SubtitleLanguage.English;
        }

        /// <summary>Applies defaults only when the player has not chosen a language yet.</summary>
        public static void Apply(GameSettings settings)
        {
            if (settings == null || settings.LanguageChosenByPlayer) return;
            Resolve(IsHindiDevice(), settings);
        }
    }
}
