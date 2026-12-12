using System;

namespace Chhalawa.Core
{
    public enum VoiceLanguage { English = 0, Hindi = 1 }

    public enum SubtitleLanguage { Off = 0, Hindi = 1, Hinglish = 2, English = 3 }

    public enum Difficulty { Story = 0, Standard = 1, Radionoise = 2 }

    [Serializable]
    public class GameSettings
    {
        public VoiceLanguage Voice = VoiceLanguage.English;
        public SubtitleLanguage Subtitles = SubtitleLanguage.English;
        public Difficulty Difficulty = Difficulty.Standard;

        // Accessibility (GDD 15.1)
        public bool SoundCaptions = true;
        public bool DirectionalAudioIndicator;
        public bool ReduceCameraShake;
        public bool FlickerCapped = true;
        public float HeadBob = 0.6f;
        public float UiScale = 1f;
        public int SubtitleSize = 1;      // 0 small, 1 default, 2 large
        public bool SpeakerLabels = true;
        public float SubtitleBackground = 0.7f;
        public bool OneHandMode;
        public bool HideSpoilersInMenus = true;

        // Language override survives a restart (GDD 14.1)
        public bool LanguageChosenByPlayer;

        public static GameSettings Defaults() => new GameSettings();

        public void Clamp()
        {
            HeadBob = Clamp01(HeadBob);
            UiScale = Math.Min(1.4f, Math.Max(0.8f, UiScale));
            SubtitleBackground = Clamp01(SubtitleBackground);
            if (SubtitleSize < 0) SubtitleSize = 0;
            if (SubtitleSize > 2) SubtitleSize = 2;
        }

        static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
