namespace webstie_BanSach.Models
{
    public partial class BookReview
    {
        [System.Data.Linq.Mapping.Column(DbType = "Bit NOT NULL", CanBeNull = false)]
        public bool Approved { get; set; }
    }

    public partial class Book
    {
        [System.Data.Linq.Mapping.Column(DbType = "Decimal(18,2)", CanBeNull = true)]
        public decimal? CoverPrice { get; set; }
        public double AverageRating { get; set; }
        public int RatingCount { get; set; }
        public long? SoldCount { get; set; }
        public int? SalesRank { get; set; }
        public string AuthorNames { get; set; }
    }
}
