using Chhalawa.Core;
using Chhalawa.Platform;
using NUnit.Framework;

namespace Chhalawa.Tests
{
    public class LocaleAutoDetectTests
    {
        [Test]
        public void HindiDevice_GetsHindiVoiceAndHindiSubtitles()
        {
            var settings = GameSettings.Defaults();
            LocaleAutoDetect.Resolve(true, settings);

            Assert.AreEqual(VoiceLanguage.Hindi, settings.Voice);
            Assert.AreEqual(SubtitleLanguage.Hindi, settings.Subtitles);
        }

        [Test]
        public void OtherDevice_GetsEnglishVoiceAndEnglishSubtitles()
        {
            var settings = GameSettings.Defaults();
            LocaleAutoDetect.Resolve(false, settings);

            Assert.AreEqual(VoiceLanguage.English, settings.Voice);
            Assert.AreEqual(SubtitleLanguage.English, settings.Subtitles);
        }

        [Test]
        public void PlayerOverride_SurvivesAutoDetect()
        {
            var settings = GameSettings.Defaults();
            settings.LanguageChosenByPlayer = true;
            settings.Voice = VoiceLanguage.English;
            settings.Subtitles = SubtitleLanguage.Hinglish;

            LocaleAutoDetect.Apply(settings);

            Assert.AreEqual(VoiceLanguage.English, settings.Voice);
            Assert.AreEqual(SubtitleLanguage.Hinglish, settings.Subtitles);
        }
    }
}
