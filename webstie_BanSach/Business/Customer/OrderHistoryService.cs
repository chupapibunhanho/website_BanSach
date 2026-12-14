using System;
using System.Collections.Generic;
using System.Linq;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business.Customer
{
    public sealed class OrderHistoryItem { public long OrderId { get; set; } public long BookId {get;set;} public bool BookAvailable {get;set;} public bool Reviewed {get;set;} public string Title { get; set; } public string CoverUrl { get; set; } public int Quantity { get; set; } public decimal UnitPrice { get; set; } }
    public sealed class OrderHistoryCard {
        public long OrderId { get; set; } public string OrderCode { get; set; } public string StatusCode { get; set; } public string PaymentStatusCode { get; set; }
        public string PaymentName { get; set; } public string PaymentCode { get; set; } public bool HasPayment {get;set;} public DateTime CreatedAtUtc { get; set; } public decimal Subtotal { get; set; } public decimal Discount { get; set; } public decimal Shipping { get; set; } public decimal? GrandTotal { get; set; }
        public bool InventoryRecorded {get;set;}
        public bool CanCancel {get{return InventoryRecorded && StatusCode=="PENDING" && PaymentStatusCode=="UNPAID" && string.Equals(PaymentCode,"COD",StringComparison.OrdinalIgnoreCase) && !HasPayment;}}
        public IList<OrderHistoryItem> Items { get; set; }
    }
    public sealed class OrderHistoryPage {
        public string Query { get; set; } public string Status { get; set; } public string Period { get; set; } public string Sort { get; set; }
        public int Page { get; set; } public int Pages { get; set; } public int Matches { get; set; } public int Total { get; set; }
        public int Processing { get; set; } public int Shipping { get; set; } public int Completed { get; set; } public int Cancelled { get; set; }
        public IList<OrderHistoryCard> Orders { get; set; }
    }
    public static class OrderHistoryLabels {
        public static string Order(string value) { switch ((value ?? "").ToUpperInvariant()) { case "PENDING": return "Chờ xác nhận"; case "CONFIRMED": return "Đã xác nhận"; case "PROCESSING": return "Đang chuẩn bị hàng"; case "SHIPPING": return "Đang giao hàng"; case "COMPLETED": return "Hoàn thành"; case "CANCELLED": return "Đã hủy"; case "RETURNED": return "Đã trả hàng"; default: return "Trạng thái khác: " + (value ?? "không có"); } }
        public static string Payment(string value) { switch ((value ?? "").ToUpperInvariant()) { case "UNPAID": return "Chưa thanh toán"; case "PENDING": return "Chờ thanh toán"; case "PAID": return "Đã thanh toán"; case "FAILED": return "Thanh toán thất bại"; case "REFUNDED": return "Đã hoàn tiền"; default: return "Trạng thái khác: " + (value ?? "không có"); } }
    }
    public sealed class OrderHistoryService {
        // Read models only. Never infer a debit or enable cancellation without evidence.
        internal static List<long> RecordedDebits(DatabaseDataContext db, params long[] ownedIds)
        {
            var markers = string.Join(",", ownedIds.Select((v, i) => "{" + i + "}"));
            try
            {
                return db.ExecuteQuery<long>("SELECT DISTINCT OrderId FROM dbo.StockMovement " +
                    "WHERE Movement='DEBIT' AND OrderId IN (" + markers + ")", ownedIds.Cast<object>().ToArray()).ToList();
            }
            catch (System.Data.SqlClient.SqlException ex) when (ex.Number == 208)
            {
                System.Diagnostics.Trace.TraceWarning("StockMovement unavailable. Customer cancellation hidden.");
                return new List<long>();
            }
        }

        public OrderHistoryPage Get(long userId, string query, string status, string period, string sort, int page) {
            if (userId <= 0) throw new ArgumentException("Tài khoản không hợp lệ.");
            query = (query ?? "").Trim(); if (query.Length > 100) throw new ArgumentException("Từ khóa tối đa 100 ký tự.");
            status = (status ?? "all").ToLowerInvariant(); period = (period ?? "all").ToLowerInvariant(); sort = (sort ?? "new").ToLowerInvariant();
            if (!new[] { "all", "pending", "preparing", "shipping", "completed", "cancelled", "returned" }.Contains(status) || !new[] { "all", "7", "30", "3m" }.Contains(period) || !new[] { "new", "old", "high", "low" }.Contains(sort)) throw new ArgumentException("Bộ lọc không hợp lệ.");
            var result = new OrderHistoryPage { Query=query, Status=status, Period=period, Sort=sort };
            using (var db = new DatabaseDataContext()) {
                db.DeferredLoadingEnabled = false;
                var owned = db.Orders.Where(o => o.UserId == userId);
                var groups = owned.GroupBy(o => o.StatusCode).Select(g => new { Status=g.Key.ToUpper(), Count=g.Count() }).ToList();
                result.Total=groups.Sum(g=>g.Count); result.Processing=groups.Where(g=>g.Status=="PENDING" || g.Status=="CONFIRMED" || g.Status=="PROCESSING").Sum(g=>g.Count);
                result.Shipping=groups.Where(g=>g.Status=="SHIPPING").Sum(g=>g.Count); result.Completed=groups.Where(g=>g.Status=="COMPLETED").Sum(g=>g.Count); result.Cancelled=groups.Where(g=>g.Status=="CANCELLED").Sum(g=>g.Count);
                var filtered=owned;
                if(query.Length>0) filtered=filtered.Where(o=>o.OrderCode.Contains(query) || (from i in db.OrderItems join b in db.Books on i.BookId equals b.BookId where i.OrderId==o.OrderId && (b.Title.Contains(query) || (b.ISBN13 != null && b.ISBN13.Contains(query))) select i.OrderId).Any());
                if(status=="pending") filtered=filtered.Where(o=>o.StatusCode=="PENDING");
                else if(status=="preparing") filtered=filtered.Where(o=>o.StatusCode=="CONFIRMED" || o.StatusCode=="PROCESSING");
                else if(status!="all") { var requested=status.ToUpperInvariant(); filtered=filtered.Where(o=>o.StatusCode==requested); }
                if(period!="all") { var today=DateTime.UtcNow.AddHours(7).Date; var start=period=="7"?today.AddDays(-6):period=="30"?today.AddDays(-29):today.AddMonths(-3); var utc=start.AddHours(-7); filtered=filtered.Where(o=>o.CreatedAtUtc>=utc); }
                result.Matches=filtered.Count(); result.Pages=Math.Max(1,(int)(((long)result.Matches+5)/6)); result.Page=Math.Max(1,Math.Min(page,result.Pages));
                IOrderedQueryable<Order> ordered;
                if(sort=="old") ordered=filtered.OrderBy(o=>o.CreatedAtUtc).ThenBy(o=>o.OrderId);
                else if(sort=="high") ordered=filtered.OrderByDescending(o=>o.GrandTotal).ThenByDescending(o=>o.OrderId);
                else if(sort=="low") ordered=filtered.OrderBy(o=>o.GrandTotal).ThenByDescending(o=>o.OrderId);
                else ordered=filtered.OrderByDescending(o=>o.CreatedAtUtc).ThenByDescending(o=>o.OrderId);
                var orders=(from o in ordered.Skip((result.Page-1)*6).Take(6) join p in db.PaymentMethods on o.PaymentMethodId equals (int?)p.MethodId into payments from p in payments.DefaultIfEmpty()
                    select new OrderHistoryCard { OrderId=o.OrderId,OrderCode=o.OrderCode,StatusCode=o.StatusCode,PaymentStatusCode=o.PaymentStatusCode,PaymentName=p==null?null:p.MethodName,PaymentCode=p==null?null:p.MethodCode,HasPayment=db.Payments.Any(payment=>payment.OrderId==o.OrderId && (payment.StatusCode!="FAILED" || payment.PaidAtUtc!=null)),CreatedAtUtc=o.CreatedAtUtc,Subtotal=o.Subtotal,Discount=o.DiscountTotal,Shipping=o.ShippingFee,GrandTotal=o.GrandTotal }).ToList();
                var ids=orders.Select(o=>o.OrderId).ToArray();
                if(ids.Length>0) {
                    var recorded = RecordedDebits(db, ids);
                    foreach(var card in orders) {
                        card.StatusCode=card.StatusCode.ToUpperInvariant();
                        card.InventoryRecorded=recorded.Contains(card.OrderId);
                    }
                }
                var items=ids.Length==0 ? new List<OrderHistoryItem>() : (from i in db.OrderItems join o in db.Orders on i.OrderId equals o.OrderId join b in db.Books on i.BookId equals b.BookId into books from b in books.DefaultIfEmpty() where o.UserId==userId && ids.Contains(i.OrderId) orderby i.OrderItemId select new OrderHistoryItem {OrderId=i.OrderId,BookId=i.BookId,BookAvailable=b!=null && b.Active && !b.IsDeleted,Title=b==null?null:b.Title,CoverUrl=b==null?null:b.CoverUrl,Quantity=i.Quantity,UnitPrice=i.UnitPrice}).ToList();
                var bookIds=items.Select(i=>i.BookId).Distinct().ToArray();var reviewed=bookIds.Length==0?new long[0]:db.BookReviews.Where(r=>r.UserId==userId && bookIds.Contains(r.BookId)).Select(r=>r.BookId).Distinct().ToArray();var reviewSet=new HashSet<long>(reviewed);foreach(var item in items)item.Reviewed=reviewSet.Contains(item.BookId);
                var byOrder=items.ToLookup(i=>i.OrderId); foreach(var order in orders) order.Items=byOrder[order.OrderId].ToList(); result.Orders=orders;
            }
            return result;
        }
    }
}
