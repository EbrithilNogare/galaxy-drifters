using GD.Features.CloudSave.Sim;
using NUnit.Framework;

namespace GD.Features.CloudSave.Tests
{
    /// <summary>What the web page is told about an Account form, and where its fields lie on the page.</summary>
    public class AccountFieldsTests
    {
        [Test]
        public void ANewAccountAsksThePasswordManagerForANewPassword() => Assert.That(
            AccountFields.Page("New account", "Create account", null, new[] { AccountField.Nickname, AccountField.NewPassword("Password"), AccountField.Again("Password again") }),
            Is.EqualTo("New account\tCreate account\t\nusername\tusername\tplain\t32\tNickname\nnew-password\tnew-password\tsecret\t128\tPassword\nnew-password-again\tnew-password\tsecret\t128\tPassword again"));

        [Test]
        public void AChangedPasswordNamesItsAccount() => Assert.That(
            AccountFields.Page("Change password", "Change password", "Ann_7", new[] { AccountField.Password("Current password") }),
            Is.EqualTo("Change password\tChange password\tAnn_7\npassword\tcurrent-password\tsecret\t128\tCurrent password"));

        [Test]
        public void AFieldLiesOnThePageInPartsOfTheCanvasFromTheTop()
        {
            var place = PagePlace.Of(480f, 810f, 960f, 864f, .25f, .5f, 1920, 1080);
            Assert.That(place.Left, Is.EqualTo(.25f).Within(1e-5f));
            Assert.That(place.Top, Is.EqualTo(.2f).Within(1e-5f));
            Assert.That(place.Width, Is.EqualTo(.25f).Within(1e-5f));
            Assert.That(place.Height, Is.EqualTo(.05f).Within(1e-5f));
            Assert.That(place.Side, Is.EqualTo(.0125f).Within(1e-5f));
            Assert.That(place.Letters, Is.EqualTo(.025f).Within(1e-5f));
        }

        [Test]
        public void TwiceThePixelsIsTheSamePlace() =>
            Assert.That(PagePlace.Of(480f, 810f, 960f, 864f, .25f, .5f, 1920, 1080).Equals(PagePlace.Of(960f, 1620f, 1920f, 1728f, .25f, .5f, 3840, 2160)), Is.True);
    }
}
