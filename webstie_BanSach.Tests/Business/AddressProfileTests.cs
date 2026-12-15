using System;
using webstie_BanSach.Business.Customer;
using Xunit;

namespace webstie_BanSach.Tests.Business
{
    public class AddressProfileTests
    {
        [Theory]
        [InlineData("Fixture", 255, true)]
        [InlineData(null, 10, false)]
        [InlineData(" ", 10, false)]
        [InlineData("Fixture", 256, false)]
        public void Usable_RecipientAndStreet_EnforcesRequiredFieldsAndLimit(string name, int length, bool expected)
        {
            var address = new ViewModels.AddressItem
            {
                Name = name, Phone = "0000000000", City = "Fixture", Line = new string('x', length)
            };

            Assert.Equal(expected, AddressService.Usable(address));
        }

        [Theory]
        [InlineData("0000000000", true)]
        [InlineData("+84000000000", true)]
        [InlineData("000000000", false)]
        [InlineData("000000000X", false)]
        public void ValidPhone_LocalAndInternationalFormats_ChecksDigits(string value, bool expected)
        {
            Assert.Equal(expected, AddressService.ValidPhone(value));
        }

        [Theory]
        [InlineData(null, true)]
        [InlineData("01234", true)]
        [InlineData("0000000", false)]
        public void ValidPostal_OptionalCode_ChecksLength(string value, bool expected)
        {
            Assert.Equal(expected, AddressService.ValidPostal(value));
        }

        [Fact]
        public void ValidText_EmbeddedControlCharacter_Rejects()
        {
            Assert.False(AddressService.ValidText("Line\nTwo", 255));
        }

        [Fact]
        public void NormalizeName_ExtraWhitespace_TrimsAndCollapses()
        {
            Assert.Equal("Demo User", ProfileService.NormalizeName("  Demo \t User  "));
        }
    }
}
