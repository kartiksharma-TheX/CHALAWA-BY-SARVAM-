using Chhalawa.Core;
using Chhalawa.Save;
using UnityEngine;

namespace Chhalawa.Platform
{
    /// <summary>Owns locale detection, device tier and the voice pack manager.</summary>
    public class PlatformServices
    {
        public Tier Tier { get; private set; }
        public VoicePackManager VoicePacks { get; private set; }
        public bool IsHindiDevice { get; private set; }

        public void Initialise(GameSettings settings, SaveSystem save)
        {
            Tier = DeviceTier.Detect();
            VoicePacks = new VoicePackManager(Application.persistentDataPath);

            IsHindiDevice = LocaleAutoDetect.IsHindiDevice();
            LocaleAutoDetect.Apply(settings);

            // Hindi selected but the pack is missing: fall back to English voice, keep Hindi subtitles.
            if (settings.Voice == VoiceLanguage.Hindi && !VoicePacks.IsHindiInstalled)
            {
                settings.Voice = VoiceLanguage.English;
                Debug.Log("[Platform] Hindi voice not installed; English voice, subtitles unchanged.");
            }

            Debug.Log($"[Platform] tier={Tier} hindiDevice={IsHindiDevice} hindiPack={VoicePacks.IsHindiInstalled}");
        }
    }
}
