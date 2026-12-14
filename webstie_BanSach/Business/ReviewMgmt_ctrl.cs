using System;
using System.Linq;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business
{
    public sealed class ReviewMgmt_ctrl : AdminList
    {
        protected override IQueryable<ManagementRow> Rows(DatabaseDataContext db, AdminQuery filter)
        {
            var reviews = db.BookReviews.Where(r => !r.IsDeleted);
            int stars;
            if (int.TryParse(filter.Kind, out stars) && stars >= 1 && stars <= 5)
                reviews = reviews.Where(r => r.Rating == stars);
            return from r in reviews
                   join b in db.Books on r.BookId equals b.BookId
                   join u in db.Users on r.UserId equals u.UserId
                   select new ManagementRow {
                       Id = r.ReviewId, Code = b.Title, Active = r.Approved, Stars = r.Rating,
                       Label = (u.FullName ?? "") + " · " + r.Rating.ToString() + " sao · " + (r.Title ?? "") + " " + (r.Comment ?? "")
                   };
        }

        public bool Save(long id, bool active)
        {
            using (var db = new DatabaseDataContext())
            {
                var review = db.BookReviews.SingleOrDefault(r => r.ReviewId == id && !r.IsDeleted);
                if (review == null) return false;
                review.UpdatedAtUtc = DateTime.UtcNow;
                review.Approved = active;
                db.SubmitChanges();
                return true;
            }
        }
    }
}
