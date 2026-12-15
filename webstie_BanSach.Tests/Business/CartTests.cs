using System;
using webstie_BanSach.Business.Customer;
using Xunit;

namespace webstie_BanSach.Tests.Business
{
    public class CartTests
    {
        [Fact]
        public void Update_ZeroQuantity_RejectsBeforeDataAccess()
        {
            var cart = new CartService();

            Assert.Throws<InvalidOperationException>(() => cart.Update(1, 1, 0));
        }

        [Fact]
        public void Remove_InvalidIdInSelection_RejectsWholeSelection()
        {
            var cart = new CartService();

            Assert.Throws<InvalidOperationException>(() => cart.Remove(1, new long[] { 1, 0 }));
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(1, 0)]
        [InlineData(1, -1)]
        [InlineData(1, 1001)]
        public void Add_InvalidBookOrQuantity_RejectsBeforeDataAccess(long bookId, int quantity)
        {
            var cart = new CartService();

            Assert.Throws<InvalidOperationException>(() => cart.Add(1, bookId, quantity));
        }

        [Fact]
        public void CombinedQuantity_AtStockAndCartLimit_Accepts()
        {
            Assert.Equal(1000, CartService.CombinedQuantity(999, 1, 1000));
        }

        [Theory]
        [InlineData(0, 1, 0)]
        [InlineData(4, 2, 5)]
        [InlineData(999, 2, 2000)]
        [InlineData(int.MaxValue, 1, int.MaxValue)]
        public void CombinedQuantity_OverStockOrCartLimit_Rejects(int current, int added, int stock)
        {
            Assert.Throws<InvalidOperationException>(() => CartService.CombinedQuantity(current, added, stock));
        }
    }
}
