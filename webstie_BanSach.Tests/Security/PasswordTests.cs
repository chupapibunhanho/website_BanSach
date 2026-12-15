using webstie_BanSach.Security;
using Xunit;

namespace webstie_BanSach.Tests.Security
{
    public class PasswordTests
    {
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("Zz9!abc")]
        [InlineData("zz9!abcd")]
        [InlineData("ZZ9!ABCD")]
        [InlineData("ZzZ!abcd")]
        [InlineData("Zz99 abc")]
        [InlineData("pASSword1!")]
        [InlineData("Zz9!alias")]
        [InlineData("Demo9!Name")]
        public void IsValid_WeakOrPersonalPassword_Rejects(string candidate)
        {
            var valid = PasswordPolicy.IsValid(candidate, "zz9!alias@example.invalid", "Demo9!Name");

            Assert.False(valid);
        }

        [Theory]
        [InlineData(8, true)]
        [InlineData(255, true)]
        [InlineData(256, false)]
        public void IsValid_LengthBoundary_EnforcesAllowedRange(int length, bool expected)
        {
            var candidate = "Zz9!" + new string('x', length - 4);

            Assert.Equal(expected, PasswordPolicy.IsValid(candidate, null, null));
        }

        [Fact]
        public void Verify_FreshSaltedHashes_AcceptsOnlyOriginalPassword()
        {
            const string input = "Fixture!91x";
            var hash = PasswordHash.Create(input);

            Assert.NotEqual(input, hash);
            Assert.NotEqual(hash, PasswordHash.Create(input));
            Assert.True(PasswordHash.Verify(hash, input));
            Assert.False(PasswordHash.Verify(hash, input + "x"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("$pbkdf2-sha256$210000$missing")]
        [InlineData("$pbkdf2-sha256$210000$!!!$!!!")]
        [InlineData("$pbkdf2-sha256$210000$AQ==$Ag==")]
        public void Verify_MissingOrMalformedHash_Rejects(string hash)
        {
            Assert.False(PasswordHash.Verify(hash, "Fixture!91x"));
        }
    }
}
