using MochiGrove.PlayerUI.Tutorial;
using NUnit.Framework;

namespace MochiGrove.PlayerUI.Tests.EditMode.Tutorial
{
    public sealed class TutorialControlGlyphTests
    {
        [TestCase("<mouse>/leftbutton", true)]
        [TestCase("<Mouse>/rightButton", false)]
        [TestCase("<Keyboard>/q", false)]
        [TestCase("<Gamepad>/rightTrigger", false)]
        [TestCase("", false)]
        public void LeftMouseHighlightUsesOnlyItsEffectiveControlPath(string path, bool expected)
        {
            var leftMouse = new TutorialControlGlyph("<Mouse>/leftButton", null);
            Assert.That(leftMouse.Matches(path, "keyboard-mouse"), Is.EqualTo(expected));
        }

        [Test]
        public void ASharedGamepadPathCanHaveDifferentControllerIcons()
        {
            const string south = "<Gamepad>/buttonSouth";
            var xbox = new TutorialControlGlyph(south, null, "xbox");
            var playStation = new TutorialControlGlyph(south, null, "playstation");
            var common = new TutorialControlGlyph(south, null);

            Assert.That(xbox.Matches(south, "playstation"), Is.False);
            Assert.That(playStation.Matches(south, "PlayStation"), Is.True);
            Assert.That(common.Matches(south, "playstation"), Is.True);
        }
    }
}
