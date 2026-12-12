using Chhalawa.UI;
using NUnit.Framework;

namespace Chhalawa.Tests
{
    public class SubtitleWrapTests
    {
        [Test]
        public void ShortLine_IsUnchanged()
        {
            Assert.AreEqual("Bhai, utha nahi?", SubtitleView.Wrap("Bhai, utha nahi?"));
        }

        [Test]
        public void LongLine_BreaksIntoTwoLines()
        {
            string input = "Devpani ke jungle mein shaam paanch ke baad peeche mat mudna, chahe kitna hi kuch bula raha ho.";
            string wrapped = SubtitleView.Wrap(input);

            StringAssert.Contains("\n", wrapped);
            foreach (var line in wrapped.Split('\n'))
                Assert.LessOrEqual(line.Length, SubtitleView.MaxCharsPerLine + 1);
        }

        [Test]
        public void NoWordIsSplitAcrossLines()
        {
            string input = "Ek band darwaza aur ek awaaz jo tumhari hai, teen saal se.";
            string wrapped = SubtitleView.Wrap(input);

            StringAssert.DoesNotContain(" ,", wrapped);
            StringAssert.DoesNotContain("\n ", wrapped);
        }
    }
}
