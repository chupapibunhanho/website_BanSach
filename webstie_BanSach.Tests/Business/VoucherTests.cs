using System;
using webstie_BanSach.Business.Customer;
using Xunit;

namespace webstie_BanSach.Tests.Business
{
    public class VoucherTests
    {
        [Theory]
        [InlineData("percent", 25, 80000, 20000)]
        [InlineData("PERCENT", 100, 500, 500)]
        [InlineData("AMOUNT", 200, 500, 200)]
        [InlineData("AMOUNT", 800, 500, 500)]
        public void Calculate_ValidVoucher_CapsAtSubtotal(string type, int value, int subtotal, int expected)
        {
            var discount = VoucherService.Calculate(type, value, subtotal);

            Assert.Equal((decimal)expected, discount);
        }

        [Fact]
        public void Calculate_HalfCent_RoundsAwayFromZero()
        {
            Assert.Equal(0.01m, VoucherService.Calculate("PERCENT", 0.5m, 1m));
        }

        [Theory]
        [InlineData("OTHER", 10, 100)]
        [InlineData("PERCENT", 101, 100)]
        [InlineData("AMOUNT", 0, 100)]
        [InlineData("AMOUNT", 20, -1)]
        public void Calculate_InvalidTerms_Rejects(string type, int value, int subtotal)
        {
            Assert.Throws<VoucherException>(() => VoucherService.Calculate(type, value, subtotal));
        }

        [Theory]
        [InlineData(false, false, 0, 0, 1)]
        [InlineData(true, true, 1, 0, 5)]
        [InlineData(true, false, 1, 2, 5)]
        [InlineData(true, false, 2, 2, 2)]
        [InlineData(true, false, 3, 2, 2)]
        public void EnsureEligible_InactiveReusedInconsistentOrFull_Rejects(
            bool active, bool reused, int used, int live, int max)
        {
            Assert.Throws<VoucherException>(() => VoucherService.EnsureEligible(active, reused, used, live, max));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(3)]
        public void EnsureEligible_UnlimitedOrLastUse_Allows(int? max)
        {
            var error = Record.Exception(() => VoucherService.EnsureEligible(true, false, 2, 1, max));

            Assert.Null(error);
        }

        [Fact]
        public void Normalize_MixedCase_TrimsWithoutChangingCase()
        {
            Assert.Equal("AbC-1", VoucherService.Normalize("  AbC-1 "));
        }
    }
}
