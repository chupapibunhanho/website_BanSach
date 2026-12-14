using System.Web.Mvc;
using System.Linq;
using System.Collections.Generic;
using webstie_BanSach.Business.Customer;

namespace webstie_BanSach.Controllers
{
    // Explicit allow-list. Never copy password, OTP or authentication fields into Razor.
    public static class CustomerDisplay
    {
        public static string InitialOf(string name) => webstie_BanSach.ViewModels.ProfileViewModel.InitialOf(name);

        public static T WithFields<T>(this T result, ViewDataDictionary fields) where T : ViewResultBase
        {
            foreach (var field in fields) result.ViewData[field.Key] = field.Value;
            return result;
        }

        public static ViewDataDictionary Fields(webstie_BanSach.ViewModels.ProfileViewModel value)
        {
            return new ViewDataDictionary
            {
                { "OriginalName", value.OriginalName },
                { "FullName", value.FullName },
                { "Email", value.Email },
                { "CreatedAtUtc", value.CreatedAtUtc },
                { "JoinedVietnam", value.JoinedVietnam }
            };
        }

        public static ViewDataDictionary Fields(webstie_BanSach.ViewModels.BookListViewModel value)
        {
            return new ViewDataDictionary
            {
                { "SelectedCategoryName", value.SelectedCategoryName },
                { "SelectedCategoryCode", value.SelectedCategoryCode },
                { "SelectedCategoryId", value.SelectedCategoryId },
                { "TotalPages", value.TotalPages },
                { "TotalCount", value.TotalCount },
                { "PageNumber", value.PageNumber },
                { "BannerBooks", value.BannerBooks?.Select(row => (BookId: row.BookId, Title: row.Title, Description: row.Description, CoverUrl: row.CoverUrl)).ToList() },
                { "AllBooksCount", value.AllBooksCount },
                { "Categories", value.Categories?.Select(row => (CategoryId: row.CategoryId, Name: row.Name, Count: row.Count)).ToList() },
                { "SearchTerm", value.SearchTerm },
                { "AuthorId", value.AuthorId },
                { "Authors", value.Authors?.Select(row => (Value: row.Value, Text: row.Text)).ToList() },
                { "PublisherId", value.PublisherId },
                { "Publishers", value.Publishers?.Select(row => (Value: row.Value, Text: row.Text)).ToList() },
                { "MinPrice", value.MinPrice },
                { "MaxPrice", value.MaxPrice },
                { "MinRating", value.MinRating },
                { "Stock", value.Stock },
                { "Sort", value.Sort },
                { "Books", value.Books.Select(b => Fields(b)).ToList() }
            };
        }

        public static ViewDataDictionary Fields(webstie_BanSach.ViewModels.AddressListViewModel value)
        {
            return new ViewDataDictionary
            {
                { "Items", value.Items?.Select(row => (Id: row.Id, Name: row.Name, Phone: row.Phone, Line: row.Line, City: row.City, IsDefault: row.IsDefault, PostalCode: row.PostalCode, Version: row.Version, Usable: AddressService.Usable(row))).ToList() }
            };
        }

        public static ViewDataDictionary Fields(webstie_BanSach.Business.Customer.OrderHistoryPage value)
        {
            return new ViewDataDictionary
            {
                { "Query", value.Query },
                { "Status", value.Status },
                { "Period", value.Period },
                { "Sort", value.Sort },
                { "Page", value.Page },
                { "Total", value.Total },
                { "Processing", value.Processing },
                { "Shipping", value.Shipping },
                { "Completed", value.Completed },
                { "Cancelled", value.Cancelled },
                { "Matches", value.Matches },
                { "Orders", value.Orders?.Select(row => (CanCancel: row.CanCancel, PaymentStatusCode: row.PaymentStatusCode, OrderCode: row.OrderCode, PaymentName: row.PaymentName, Discount: row.Discount, Subtotal: row.Subtotal, Shipping: row.Shipping, CreatedAtUtc: row.CreatedAtUtc, Items: row.Items?.Select(line => (BookAvailable: line.BookAvailable, BookId: line.BookId, UnitPrice: line.UnitPrice, Reviewed: line.Reviewed, Quantity: line.Quantity, Title: line.Title, CoverUrl: line.CoverUrl)).ToList(), StatusCode: row.StatusCode, GrandTotal: row.GrandTotal, OrderId: row.OrderId)).ToList() },
                { "Pages", value.Pages }
            };
        }

        public static ViewDataDictionary Fields(webstie_BanSach.ViewModels.BookDetailViewModel value)
        {
            return new ViewDataDictionary
            {
                { "BookBookId", value.Book.BookId },
                { "BookCategoryId", value.Book.CategoryId },
                { "BookTitle", value.Book.Title },
                { "BookCreatedAtUtc", value.Book.CreatedAtUtc },
                { "BookCoverUrl", value.Book.CoverUrl },
                { "BookDescription", value.Book.Description },
                { "BookAverageRating", value.Book.AverageRating },
                { "BookRatingCount", value.Book.RatingCount },
                { "BookPrice", value.Book.Price },
                { "BookStock", value.Book.Stock },
                { "BookSoldCount", value.Book.SoldCount },
                { "BookSalesRank", value.Book.SalesRank },
                { "BookISBN13", value.Book.ISBN13 },
                { "Category", value.Category },
                { "Authors", value.Authors },
                { "Publisher", value.Publisher },
                { "RatingCounts", value.RatingCounts },
                { "ReviewPage", Fields(value.ReviewPage) },
                { "RelatedBooks", value.RelatedBooks.Select(b => Fields(b)).ToList() },
                { "BoughtTogether", value.BoughtTogether.Select(b => Fields(b)).ToList() }
            };
        }

        public static ViewDataDictionary Fields(webstie_BanSach.Business.Customer.CheckoutFlow value)
        {
            return new ViewDataDictionary
            {
                { "UserId", value.UserId },
                { "Token", value.Token },
                { "SelectedAddressId", value.SelectedAddressId },
                { "SelectedAddressVersion", value.SelectedAddressVersion },
                { "Name", value.Name },
                { "Phone", value.Phone },
                { "Email", value.Email },
                { "InitialIssue", value.Verification?.IssueFor(value.Email) },
                { "EmailRevision", value.EmailRevision },
                { "City", value.City },
                { "Ward", value.Ward },
                { "Address", value.Address },
                { "Subtotal", value.Quote.Subtotal },
                { "ShippingFee", CheckoutOrderService.ShippingFee },
                { "QuoteLines", value.Quote.Lines?.Select(row => (Title: row.Title, Quantity: row.Quantity, UnitPrice: row.UnitPrice, CoverUrl: row.CoverUrl, LineTotal: row.LineTotal)).ToList() },
                { "VoucherCode", value.VoucherCode },
                { "VoucherDiscount", value.VoucherDiscount },
                { "Addresses", value.Addresses?.Select(row => (Id: row.Id, Name: row.Name, Phone: row.Phone, Line: row.Line, City: row.City, IsDefault: row.IsDefault, PostalCode: row.PostalCode, Version: row.Version, Usable: AddressService.Usable(row))).ToList() },
                { "OrderCode", value.OrderCode },
                { "OrderCreatedAtUtc", value.OrderCreatedAtUtc },
                { "OrderSubtotal", value.OrderSubtotal },
                { "OrderVoucherCode", value.OrderVoucherCode },
                { "OrderDiscount", value.OrderDiscount },
                { "OrderShipping", value.OrderShipping },
                { "OrderId", value.OrderId }
            };
        }

        public static ViewDataDictionary Fields(webstie_BanSach.ViewModels.AddressRequest value)
        {
            return new ViewDataDictionary
            {
                { "AddressId", value.AddressId },
                { "Version", value.Version },
                { "FromCheckout", value.FromCheckout },
                { "RecipientName", value.RecipientName },
                { "PhoneNumber", value.PhoneNumber },
                { "City", value.City },
                { "Ward", value.Ward },
                { "AddressLine1", value.AddressLine1 },
                { "PostalCode", value.PostalCode },
                { "IsDefault", value.IsDefault }
            };
        }

        public static ViewDataDictionary Fields(webstie_BanSach.Models.Book value)
        {
            return new ViewDataDictionary
            {
                { "AverageRating", value.AverageRating },
                { "CoverUrl", value.CoverUrl },
                { "CreatedAtUtc", value.CreatedAtUtc },
                { "BookId", value.BookId },
                { "Title", value.Title },
                { "SalesRank", value.SalesRank },
                { "AuthorNames", value.AuthorNames },
                { "Description", value.Description },
                { "Price", value.Price },
                { "SoldCount", value.SoldCount },
                { "Stock", value.Stock }
            };
        }

        public static ViewDataDictionary Fields(webstie_BanSach.ViewModels.ForgotPasswordViewModel value)
        {
            return new ViewDataDictionary
            {
                { "Email", value.Email }
            };
        }

        public static ViewDataDictionary Fields(webstie_BanSach.ViewModels.RegisterViewModel value)
        {
            return new ViewDataDictionary
            {
                { "FullName", value.FullName },
                { "Email", value.Email },
                { "AgreeTerms", value.AgreeTerms }
            };
        }

        public static ViewDataDictionary Fields(webstie_BanSach.ViewModels.WishlistViewModel value)
        {
            return new ViewDataDictionary
            {
                { "TotalCount", value.TotalCount },
                { "OwnerKey", value.OwnerKey },
                { "Search", value.Search },
                { "Sort", value.Sort },
                { "Items", value.Items?.Select(row => (BookId: row.BookId, Price: row.Price, Stock: row.Stock, RatingCount: row.RatingCount, Authors: row.Authors, Rating: row.Rating, Title: row.Title, CoverUrl: row.CoverUrl, Available: row.Available)).ToList() },
                { "Pages", value.Pages },
                { "Page", value.Page }
            };
        }

        public static ViewDataDictionary Fields(webstie_BanSach.ViewModels.ReviewPageViewModel value)
        {
            return new ViewDataDictionary
            {
                { "BookId", value.BookId },
                { "Rating", value.Rating },
                { "Sort", value.Sort },
                { "Reviews", value.Reviews?.Select(row => (Title: row.Title, ReviewerName: row.ReviewerName, Rating: row.Rating, Comment: row.Comment, CreatedAtUtc: row.CreatedAtUtc, VerifiedPurchase: row.VerifiedPurchase)).ToList() },
                { "TotalPages", value.TotalPages },
                { "Page", value.Page }
            };
        }


        public static ViewDataDictionary Fields(webstie_BanSach.ViewModels.QuickViewModel value)
        {
            return new ViewDataDictionary
            {
                { "BookBookId", value.Book.BookId },
                { "BookCategoryId", value.Book.CategoryId },
                { "BookTitle", value.Book.Title },
                { "BookCreatedAtUtc", value.Book.CreatedAtUtc },
                { "BookCoverUrl", value.Book.CoverUrl },
                { "BookDescription", value.Book.Description },
                { "BookAverageRating", value.Book.AverageRating },
                { "BookRatingCount", value.Book.RatingCount },
                { "BookPrice", value.Book.Price },
                { "BookStock", value.Book.Stock },
                { "BookSoldCount", value.Book.SoldCount },
                { "BookSalesRank", value.Book.SalesRank },
                { "BookISBN13", value.Book.ISBN13 },
                { "Authors", value.Authors },
                { "Publisher", value.Publisher },
                { "Category", value.Category }
            };
        }

        public static ViewDataDictionary Fields(webstie_BanSach.Business.Customer.OrderDetailModel value)
        {
            return new ViewDataDictionary
            {
                { "Code", value.Code },
                { "Created", value.Created },
                { "Status", value.Status },
                { "Shipped", value.Shipped },
                { "Delivered", value.Delivered },
                { "Completed", value.Completed },
                { "Name", value.Name },
                { "Phone", value.Phone },
                { "Email", value.Email },
                { "Address", value.Address },
                { "PaymentName", value.PaymentName },
                { "PaymentStatus", value.PaymentStatus },
                { "CanReorder", value.CanReorder },
                { "OrderId", value.OrderId },
                { "Items", value.Items?.Select(row => (BookId: row.BookId, Available: row.Available, UnitPrice: row.UnitPrice, ReorderReason: row.ReorderReason, InCart: row.InCart, Reviewed: row.Reviewed, Quantity: row.Quantity, Title: row.Title, CoverUrl: row.CoverUrl, CurrentPrice: row.CurrentPrice)).ToList() },
                { "Voucher", value.Voucher },
                { "Subtotal", value.Subtotal },
                { "Discount", value.Discount },
                { "Shipping", value.Shipping },
                { "Total", value.Total },
                { "CanCancel", value.CanCancel }
            };
        }

        public static ViewDataDictionary Fields(webstie_BanSach.Business.Customer.ReviewWriteModel value)
        {
            return new ViewDataDictionary
            {
                { "BookId", value.BookId },
                { "CoverUrl", value.CoverUrl },
                { "BookTitle", value.BookTitle },
                { "Authors", value.Authors },
                { "Eligible", value.Eligible },
                { "Existing", value.Existing },
                { "Hidden", value.Hidden },
                { "ExistingRating", value.ExistingRating },
                { "ExistingTitle", value.ExistingTitle },
                { "ExistingComment", value.ExistingComment },
                { "Ordered", value.Ordered },
                { "Rating", value.Rating },
                { "Title", value.Title },
                { "Comment", value.Comment }
            };
        }

        public static ViewDataDictionary Fields(webstie_BanSach.ViewModels.LoginViewModel value)
        {
            return new ViewDataDictionary
            {
                { "ReturnUrl", value.ReturnUrl },
                { "Email", value.Email },
                { "RememberMe", value.RememberMe }
            };
        }
    }
}
