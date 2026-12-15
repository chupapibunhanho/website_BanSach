using System;
using webstie_BanSach.Business.Customer;
using Xunit;

namespace webstie_BanSach.Tests.Business
{
    public class CheckoutTests
    {
        [Fact]
        public void Validate_MultipleLines_KeepsShippingSeparateFromSubtotal()
        {
            var lines = new[]
            {
                new CheckoutQuoteLine { UnitPrice = 12000.50m, Quantity = 3 },
                new CheckoutQuoteLine { UnitPrice = 20000m, Quantity = 1 }
            };

            var quote = CheckoutQuoteService.Validate(lines);

            Assert.Equal(36001.50m, lines[0].LineTotal);
            Assert.Equal(56001.50m, quote.Subtotal);
            Assert.Equal(25000m, CheckoutOrderService.ShippingFee);
        }

        [Fact]
        public void Validate_ExactMaximumSubtotal_Accepts()
        {
            var line = new CheckoutQuoteLine { UnitPrice = 9999999999.99m, Quantity = 1 };

            Assert.Equal(9999999999.99m, CheckoutQuoteService.Validate(new[] { line }).Subtotal);
        }

        [Theory]
        [InlineData(-1, 1)]
        [InlineData(10000000, 1000)]
        public void Validate_NegativePriceOrExcessSubtotal_Rejects(int price, int quantity)
        {
            var line = new CheckoutQuoteLine { UnitPrice = price, Quantity = quantity };

            Assert.Throws<InvalidOperationException>(() => CheckoutQuoteService.Validate(new[] { line }));
        }

        [Fact]
        public void Validate_EmptyQuote_Rejects()
        {
            Assert.Throws<InvalidOperationException>(() => CheckoutQuoteService.Validate(Array.Empty<CheckoutQuoteLine>()));
        }

        [Fact]
        public void Cart_DuplicateItemIds_RejectsBeforeDataAccess()
        {
            var service = new CheckoutQuoteService();

            Assert.Throws<InvalidOperationException>(() => service.Cart(1, new long[] { 7, 7 }));
        }
    }
}
