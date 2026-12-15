using System;
using webstie_BanSach.Business.Customer;
using Xunit;

namespace webstie_BanSach.Tests.Business
{
    public class ReviewTests
    {
        [Theory]
        [InlineData(1, 0, 1)]
        [InlineData(5, 100, 1000)]
        public void ValidateInput_ValidBoundaries_Accepts(int rating, int titleLength, int commentLength)
        {
            var title = new string('a', titleLength);
            var comment = new string('b', commentLength);

            var error = Record.Exception(() => ReviewService.ValidateInput(rating, title, comment));

            Assert.Null(error);
        }

        [Theory]
        [InlineData(0, 1, 1)]
        [InlineData(6, 1, 1)]
        [InlineData(3, 101, 1)]
        [InlineData(3, 1, 1001)]
        public void ValidateInput_OutOfRange_Rejects(int rating, int titleLength, int commentLength)
        {
            var title = new string('a', titleLength);
            var comment = new string('b', commentLength);

            Assert.Throws<InvalidOperationException>(() => ReviewService.ValidateInput(rating, title, comment));
        }

        [Fact]
        public void Create_WhitespaceComment_RejectsBeforeDataAccess()
        {
            var service = new ReviewService();

            Assert.Throws<InvalidOperationException>(() => service.Create(1, 1, 3, null, "  "));
        }
    }
}
