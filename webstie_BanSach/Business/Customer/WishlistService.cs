using System;
using System.Collections.Generic;
using System.Linq;
using System.Transactions;
using webstie_BanSach.Models;
using webstie_BanSach.ViewModels;
using webstie_BanSach.Security;

namespace webstie_BanSach.Business.Customer {
    public sealed class WishlistSnapshot { public long Total { get; set; } public long? BookId { get; set; } }
    public sealed class WishlistCartItem
    {
        public long BookId { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; }
    }

    public sealed class WishlistService {
        private readonly Func<DatabaseDataContext> createContext;
        public WishlistService() : this(() => new DatabaseDataContext()) { }
        public WishlistService(Func<DatabaseDataContext> createContext) { this.createContext=createContext ?? throw new ArgumentNullException("createContext"); }
        public static string OwnerKey(long userId) { return RegistrationOtp.Key("wishlist-owner\n"+userId.ToString(System.Globalization.CultureInfo.InvariantCulture)); }
        private static TransactionScope Transaction() { return new TransactionScope(TransactionScopeOption.Required,new TransactionOptions { IsolationLevel=IsolationLevel.Serializable,Timeout=TimeSpan.FromSeconds(25) }); }
        private static void LockUser(DatabaseDataContext db,long userId) {
            if(!db.ExecuteQuery<long>("SELECT u.UserId FROM dbo.Users u WITH (UPDLOCK,HOLDLOCK) JOIN dbo.Roles r ON r.RoleId=u.RoleId WHERE u.UserId={0} AND u.IsActive=1 AND r.RoleName='CUSTOMER'",userId).Any()) throw new InvalidOperationException("Tài khoản không còn hợp lệ.");
        }
        public long Count(long userId) { using(var db=createContext()) return db.Favorites.LongCount(x=>x.UserId==userId); }
        public long[] Status(long userId,long[] ids) { using(var db=createContext()) return db.Favorites.Where(x=>x.UserId==userId && ids.Contains(x.BookId)).Select(x=>x.BookId).ToArray(); }
        public IList<WishlistSnapshot> Snapshot(long userId,long[] ids) {
            var args=new List<object>{userId};
            var indexes=ids.Select(id=>{args.Add(id);return "{"+(args.Count-1)+"}";}).ToArray();
            var join=ids.Length==0?"1=0":"f.UserId={0} AND f.BookId IN ("+string.Join(",",indexes)+")";
            using(var db=createContext()) return db.ExecuteQuery<WishlistSnapshot>("SELECT totals.Total,f.BookId FROM (SELECT COUNT_BIG(*) AS Total FROM dbo.Favorites WHERE UserId={0}) totals LEFT JOIN dbo.Favorites f ON "+join,args.ToArray()).ToList();
        }
        public void Set(long userId,long bookId,bool wanted) {
            if(bookId<=0) throw new InvalidOperationException("Sách không hợp lệ.");
            using(var tx=Transaction()) using(var db=createContext()) {
                LockUser(db,userId); var item=db.Favorites.SingleOrDefault(x=>x.UserId==userId && x.BookId==bookId);
                if(wanted && item==null) {
                    if(!db.Books.Any(b=>b.BookId==bookId && b.Active && !b.IsDeleted)) throw new InvalidOperationException("Sách không tồn tại hoặc không còn kinh doanh.");
                    db.Favorites.InsertOnSubmit(new Favorite { UserId=userId, BookId=bookId, CreatedAtUtc=DateTime.UtcNow }); db.SubmitChanges();
                } else if(!wanted && item!=null) { db.Favorites.DeleteOnSubmit(item); db.SubmitChanges(); }
                tx.Complete();
            }
        }
        public void Remove(long userId,long[] ids) {
            if(ids==null || ids.Length==0 || ids.Length>100 || ids.Any(x=>x<=0)) throw new InvalidOperationException("Danh sách sách không hợp lệ.");
            ids=ids.Distinct().ToArray(); using(var tx=Transaction()) using(var db=createContext()) {
                LockUser(db,userId); var items=db.Favorites.Where(x=>x.UserId==userId && ids.Contains(x.BookId)).ToList();
                if(items.Count!=ids.Length) throw new OwnedResourceNotFoundException();
                db.Favorites.DeleteAllOnSubmit(items); db.SubmitChanges(); tx.Complete();
            }
        }
        public IList<WishlistCartItem> AddSelectedToCart(long userId, long[] ids, out long count)
        {
            ids = ids.Distinct().ToArray();
            if (Owned(userId, ids).Length != ids.Length) throw new OwnedResourceNotFoundException();

            var cart = new CartService();
            var results = new List<WishlistCartItem>();
            foreach (var id in ids)
            {
                var item = new WishlistCartItem { BookId = id };
                try
                {
                    cart.Add(userId, id, 1);
                    item.Success = true;
                    item.Message = "Đã thêm vào giỏ.";
                }
                catch (InvalidOperationException)
                {
                    item.Message = "Sách không khả dụng hoặc số lượng vượt tồn kho.";
                }
                catch (Exception ex) when (ex is System.Data.SqlClient.SqlException || ex is TransactionException || ex is TimeoutException)
                {
                    item.Message = "Lỗi xử lý; vui lòng kiểm tra giỏ hàng trước khi thử lại.";
                }
                results.Add(item);
            }
            count = cart.Count(userId);
            return results;
        }

        public long[] Owned(long userId,long[] ids) { using(var db=createContext()) return db.Favorites.Where(x=>x.UserId==userId && ids.Contains(x.BookId)).Select(x=>x.BookId).ToArray(); }
        public WishlistViewModel Get(long userId,string search,string sort,int page) {
            search=(search ?? "").Trim(); if(search.Length>200) throw new InvalidOperationException("Từ khóa quá dài.");
            var orders=new Dictionary<string,string> { {"new","f.CreatedAtUtc DESC,f.BookId DESC"},{"old","f.CreatedAtUtc ASC,f.BookId ASC"},{"price_asc","b.Price ASC,f.BookId DESC"},{"price_desc","b.Price DESC,f.BookId DESC"},{"title","b.Title COLLATE Latin1_General_100_CI_AI ASC,f.BookId DESC"} };
            if(!orders.ContainsKey(sort ?? "")) sort="new";
            using(var db=createContext()) {
                var total=db.Favorites.Count(f=>f.UserId==userId);
                var args=new List<object>{userId}; var where=" WHERE f.UserId={0}";
                if(search.Length>0){ var pattern="%"+search.Replace("~","~~").Replace("%","~%").Replace("_","~_").Replace("[","~[")+"%"; args.Add(pattern);
                    where+=" AND (b.Title COLLATE Latin1_General_100_CI_AI LIKE {1} ESCAPE N'~' OR b.ISBN13 COLLATE Latin1_General_100_CI_AI LIKE {1} ESCAPE N'~' OR EXISTS (SELECT 1 FROM dbo.BookAuthors ba JOIN dbo.Authors a ON a.AuthorId=ba.AuthorId WHERE ba.BookId=b.BookId AND a.IsDeleted=0 AND a.AuthorName COLLATE Latin1_General_100_CI_AI LIKE {1} ESCAPE N'~'))"; }
                var from=" FROM dbo.Favorites f JOIN dbo.Books b ON b.BookId=f.BookId";
                var matched=db.ExecuteQuery<int>("SELECT COUNT(*)"+from+where,args.ToArray()).Single(); const int size=20;
                var pages=(int)Math.Ceiling(matched/(double)size); page=Math.Max(1,Math.Min(page,Math.Max(1,pages)));
                var skip=args.Count; args.Add((page-1)*size); var take=args.Count; args.Add(size);
                var ids=db.ExecuteQuery<long>("SELECT f.BookId"+from+where+" ORDER BY "+orders[sort]+" OFFSET {"+skip+"} ROWS FETCH NEXT {"+take+"} ROWS ONLY",args.ToArray()).ToList();
                var books=db.Books.Where(b=>ids.Contains(b.BookId)).Select(b=>new WishlistItemViewModel { BookId=b.BookId,Title=b.Title,CoverUrl=b.CoverUrl,Price=b.Price,Stock=b.Stock,Available=b.Active && !b.IsDeleted }).ToList();
                if(ids.Count>0){ var authors=(from ba in db.BookAuthors join a in db.Authors on ba.AuthorId equals a.AuthorId where ids.Contains(ba.BookId) && !a.IsDeleted select new {ba.BookId,a.AuthorName}).ToList().GroupBy(x=>x.BookId).ToDictionary(g=>g.Key,g=>string.Join(", ",g.Select(x=>x.AuthorName).Distinct()));
                    var ratings=db.BookReviews.Where(r=>ids.Contains(r.BookId) && !r.IsDeleted && r.Approved && r.Rating>0).GroupBy(r=>r.BookId).Select(g=>new {Id=g.Key,Avg=g.Average(x=>(double)x.Rating),Count=g.Count()}).ToDictionary(x=>x.Id);
                    foreach(var book in books){ string author; book.Authors=authors.TryGetValue(book.BookId,out author)?author:""; if(ratings.TryGetValue(book.BookId,out var rating)){book.Rating=rating.Avg;book.RatingCount=rating.Count;} } }
                return new WishlistViewModel { Items=books.OrderBy(x=>ids.IndexOf(x.BookId)).ToList(),TotalCount=total,MatchedCount=matched,Page=page,Pages=pages,Search=search,Sort=sort,OwnerKey=OwnerKey(userId) };
            }
        }
    }
}
