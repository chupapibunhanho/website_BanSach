using System;
using webstie_BanSach.Business.Customer;
using Xunit;

namespace webstie_BanSach.Tests.Business
{
    public class CancellationTests
    {
        [Theory]
        [InlineData("PENDING", "UNPAID", "cod", true, false, true)]
        [InlineData("CONFIRMED", "UNPAID", "COD", true, false, false)]
        [InlineData("SHIPPING", "UNPAID", "COD", true, false, false)]
        [InlineData("COMPLETED", "UNPAID", "COD", true, false, false)]
        [InlineData("CANCELLED", "UNPAID", "COD", true, false, false)]
        [InlineData("PENDING", "PAID", "COD", true, false, false)]
        [InlineData("PENDING", "UNPAID", "BANK", true, false, false)]
        [InlineData("PENDING", "UNPAID", "COD", false, false, false)]
        [InlineData("PENDING", "UNPAID", "COD", true, true, false)]
        public void CanCancel_OrderConditions_ControlAvailability(string status, string payment,
            string method, bool recorded, bool hasPayment, bool expected)
        {
            var card = new OrderHistoryCard
            {
                StatusCode = status, PaymentStatusCode = payment, PaymentCode = method,
                InventoryRecorded = recorded, HasPayment = hasPayment
            };

            Assert.Equal(expected, card.CanCancel);
        }
    }
}
