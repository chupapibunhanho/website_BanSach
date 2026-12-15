using webstie_BanSach.Controllers;
using Xunit;

namespace webstie_BanSach.Tests.Business
{
    public class AccountTests
    {
        [Theory]
        [InlineData("demo+qa@example.invalid", true)]
        [InlineData("not-an-address", false)]
        [InlineData("Demo <demo@example.invalid>", false)]
        [InlineData(null, false)]
        public void ValidEmail_InputFormat_AcceptsOnlyBareEmailAddress(string email, bool expected)
        {
            var valid = AccountController.ValidEmail(email);

            Assert.Equal(expected, valid);
        }
    }
}
