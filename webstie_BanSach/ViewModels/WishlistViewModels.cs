using System.Collections.Generic;
namespace webstie_BanSach.ViewModels {
    public sealed class WishlistItemViewModel {
        public long BookId { get; set; } public string Title { get; set; } public string CoverUrl { get; set; }
        public string Authors { get; set; } public decimal Price { get; set; } public int Stock { get; set; }
        public bool Available { get; set; } public double Rating { get; set; } public int RatingCount { get; set; }
    }
    public sealed class WishlistViewModel {
        public IList<WishlistItemViewModel> Items { get; set; } public int TotalCount { get; set; } public int MatchedCount { get; set; }
        public int Page { get; set; } public int Pages { get; set; } public string Search { get; set; } public string Sort { get; set; } public string OwnerKey { get; set; }
    }
}
