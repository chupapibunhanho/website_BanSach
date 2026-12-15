using System;
using System.Linq;
using System.Transactions;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business.Customer {
    public sealed class ReviewWriteModel { public long BookId {get;set;} public string BookTitle {get;set;} public string CoverUrl {get;set;} public string Authors {get;set;} public int Rating {get;set;} public string Title {get;set;} public string Comment {get;set;} public bool Eligible {get;set;} public bool Existing {get;set;} public bool Hidden {get;set;} public bool Ordered {get;set;} public int ExistingRating {get;set;} public string ExistingTitle {get;set;} public string ExistingComment {get;set;} }
    public sealed class ReviewService {
        public ReviewWriteModel GetState(DatabaseDataContext db,long userId,long bookId) {
            return db.Books.Where(b=>b.BookId==bookId && b.Active && !b.IsDeleted).Select(b=>new ReviewWriteModel {
                BookId=b.BookId,Existing=db.BookReviews.Any(r=>r.BookId==b.BookId && r.UserId==userId),
                Hidden=db.BookReviews.Any(r=>r.BookId==b.BookId && r.UserId==userId) && !db.BookReviews.Any(r=>r.BookId==b.BookId && r.UserId==userId && !r.IsDeleted && r.Approved),
                Eligible=(from o in db.Orders join i in db.OrderItems on o.OrderId equals i.OrderId where o.UserId==userId && o.StatusCode=="COMPLETED" && i.BookId==b.BookId select o.OrderId).Any(),
                Ordered=(from o in db.Orders join i in db.OrderItems on o.OrderId equals i.OrderId where o.UserId==userId && i.BookId==b.BookId select o.OrderId).Any()
            }).SingleOrDefault();
        }
        public ReviewWriteModel Get(DatabaseDataContext db,long userId,long bookId) {
            var book=db.Books.Where(b=>b.BookId==bookId && b.Active && !b.IsDeleted).Select(b=>new {b.BookId,b.Title,b.CoverUrl}).SingleOrDefault(); if(book==null)return null;
            var review=db.BookReviews.Where(r=>r.BookId==bookId && r.UserId==userId).OrderBy(r=>r.IsDeleted).Select(r=>new {r.Rating,r.Title,r.Comment,r.IsDeleted,r.Approved}).FirstOrDefault();
            var orders=from o in db.Orders join i in db.OrderItems on o.OrderId equals i.OrderId where o.UserId==userId && i.BookId==bookId select o.StatusCode;
            var eligible=orders.Any(s=>s=="COMPLETED");
            var authors=(from ba in db.BookAuthors join a in db.Authors on ba.AuthorId equals a.AuthorId where ba.BookId==bookId && !a.IsDeleted select a.AuthorName).ToList();
            return new ReviewWriteModel {BookId=book.BookId,BookTitle=book.Title,CoverUrl=book.CoverUrl,Authors=string.Join(", ",authors),Existing=review!=null,Hidden=review!=null && (review.IsDeleted || !review.Approved),ExistingRating=review==null?0:review.Rating,ExistingTitle=review==null?null:review.Title,ExistingComment=review==null?null:review.Comment,Eligible=eligible,Ordered=!eligible && orders.Any()};
        }
        public ReviewWriteModel Get(long userId,long bookId) {using(var db=new DatabaseDataContext())return Get(db,userId,bookId);}
        internal static void ValidateInput(int rating, string title, string comment) {
            if(rating<1 || rating>5)throw new InvalidOperationException("Vui lòng chọn từ 1 đến 5 sao.");
            if(title.Length>100)throw new InvalidOperationException("Tiêu đề tối đa 100 ký tự.");
            if(comment.Length==0 || comment.Length>1000)throw new InvalidOperationException("Nhận xét bắt buộc và tối đa 1.000 ký tự.");
        }

        public void Create(long userId,long bookId,int rating,string title,string comment) {
            title=(title??"").Trim();comment=(comment??"").Trim();
            ValidateInput(rating, title, comment);
            using(var tx=new TransactionScope(TransactionScopeOption.Required,new TransactionOptions {IsolationLevel=IsolationLevel.Serializable,Timeout=TimeSpan.FromSeconds(25)})) using(var db=new DatabaseDataContext()) {
                db.Connection.Open();
                if(!db.ExecuteQuery<long>("SELECT u.UserId FROM dbo.Users u WITH (UPDLOCK,HOLDLOCK) JOIN dbo.Roles r ON u.RoleId=r.RoleId WHERE u.UserId={0} AND u.IsActive=1 AND UPPER(r.RoleName)='CUSTOMER'",userId).Any())throw new InvalidOperationException("Tài khoản không còn hợp lệ.");
                if(!db.Books.Any(b=>b.BookId==bookId && b.Active && !b.IsDeleted))throw new InvalidOperationException("Sách không còn khả dụng.");
                if(db.BookReviews.Any(r=>r.BookId==bookId && r.UserId==userId))throw new InvalidOperationException("Bạn đã có đánh giá cho sách này.");
                if(!(from o in db.Orders join i in db.OrderItems on o.OrderId equals i.OrderId where o.UserId==userId && o.StatusCode=="COMPLETED" && i.BookId==bookId select o.OrderId).Any())throw new InvalidOperationException("Chỉ khách đã mua và nhận sách mới có thể đánh giá.");
                var now=DateTime.UtcNow;db.BookReviews.InsertOnSubmit(new BookReview {BookId=bookId,UserId=userId,Rating=(byte)rating,Title=title.Length==0?null:title,Comment=comment,CreatedAtUtc=now,UpdatedAtUtc=now,IsDeleted=false});db.SubmitChanges();tx.Complete();
            }
        }
    }
}
