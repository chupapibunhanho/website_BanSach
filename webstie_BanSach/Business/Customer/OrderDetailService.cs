using System;
using System.Collections.Generic;
using System.Linq;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business.Customer {
    public sealed class OrderDetailItem {
        public long BookId {get;set;} public string Title {get;set;} public string CoverUrl {get;set;} public int Quantity {get;set;} public decimal UnitPrice {get;set;}
        public decimal CurrentPrice {get;set;} public int Stock {get;set;} public int InCart {get;set;} public bool Available {get;set;} public bool Reviewed {get;set;}
        public string ReorderReason {get;set;}
    }
    public sealed class OrderDetailModel {
        public long OrderId {get;set;} public string Code {get;set;} public string Status {get;set;} public string PaymentStatus {get;set;} public string PaymentName {get;set;} public string PaymentCode {get;set;} public bool HasPayment {get;set;}
        public bool InventoryRecorded {get;set;}
        public bool CanCancel {get{return InventoryRecorded && Status=="PENDING" && PaymentStatus=="UNPAID" && string.Equals(PaymentCode,"COD",StringComparison.OrdinalIgnoreCase) && !HasPayment;}}
        public string Name {get;set;} public string Email {get;set;} public string Phone {get;set;} public string Address {get;set;} public string Voucher {get;set;}
        public DateTime Created {get;set;} public DateTime? Shipped {get;set;} public DateTime? Delivered {get;set;} public DateTime? Completed {get;set;}
        public decimal Subtotal {get;set;} public decimal Discount {get;set;} public decimal Shipping {get;set;} public decimal? Total {get;set;}
        public IList<OrderDetailItem> Items {get;set;} public bool CanReorder {get {return Status=="COMPLETED" || Status=="CANCELLED" || Status=="RETURNED";}}
    }
    public sealed class OrderDetailService {
        public OrderDetailModel Get(long userId,long id) {
            if(userId<=0 || id<=0) return null;
            using(var db=new DatabaseDataContext()) {
                db.DeferredLoadingEnabled=false;
                var order=(from o in db.Orders join p in db.PaymentMethods on o.PaymentMethodId equals (int?)p.MethodId into payments from p in payments.DefaultIfEmpty()
                    where o.UserId==userId && o.OrderId==id
                    select new OrderDetailModel { OrderId=o.OrderId,Code=o.OrderCode,Status=o.StatusCode,PaymentStatus=o.PaymentStatusCode,PaymentName=p==null?null:p.MethodName,PaymentCode=p==null?null:p.MethodCode,HasPayment=db.Payments.Any(payment=>payment.OrderId==o.OrderId && (payment.StatusCode!="FAILED" || payment.PaidAtUtc!=null)),
                        Name=o.BuyerName,Email=o.BuyerEmail,Phone=o.BuyerPhone,Address=o.ShipAddress,Created=o.CreatedAtUtc,Shipped=o.ShippedAtUtc,Delivered=o.DeliveredAtUtc,Completed=o.CompletedAtUtc,
                        Subtotal=o.Subtotal,Discount=o.DiscountTotal,Shipping=o.ShippingFee,Total=o.GrandTotal }).SingleOrDefault();
                if(order==null) return null;
                order.Status=order.Status.ToUpperInvariant();
                order.Voucher=(from r in db.CouponRedemptions join c in db.Coupons on r.CouponId equals c.CouponId where r.OrderId==id && r.UserId==userId select c.Code).FirstOrDefault();
                var rows=(from i in db.OrderItems join o in db.Orders on i.OrderId equals o.OrderId join b in db.Books on i.BookId equals b.BookId into books from b in books.DefaultIfEmpty()
                          where o.UserId==userId && o.OrderId==id orderby i.OrderItemId
                          select new {i.BookId,i.Quantity,i.UnitPrice,Title=b==null?null:b.Title,Cover=b==null?null:b.CoverUrl,Price=b==null?0m:b.Price,Stock=b==null?0:b.Stock,Available=b!=null && b.Active && !b.IsDeleted}).ToList();
                order.InventoryRecorded = CheckoutInventory.Matches(order.Code, userId,
                    rows.Select(i => (i.BookId, i.Quantity)));
                var cart=(from c in db.ShoppingCarts join i in db.CartItems on c.CartId equals i.CartId where c.UserId==userId select new {i.BookId,i.Quantity}).ToDictionary(x=>x.BookId,x=>x.Quantity);
                var bookIds=rows.Select(x=>x.BookId).Distinct().ToArray();var reviewed=bookIds.Length==0?new long[0]:db.BookReviews.Where(r=>r.UserId==userId && bookIds.Contains(r.BookId)).Select(r=>r.BookId).Distinct().ToArray();var reviewSet=new HashSet<long>(reviewed);
                var totals=rows.GroupBy(x=>x.BookId).ToDictionary(g=>g.Key,g=>g.Sum(x=>(long)x.Quantity));
                order.Items=rows.Select(r=> { int inCart; cart.TryGetValue(r.BookId,out inCart); var needed=totals[r.BookId]; return new OrderDetailItem {BookId=r.BookId,Title=r.Title,CoverUrl=r.Cover,Quantity=r.Quantity,UnitPrice=r.UnitPrice,CurrentPrice=r.Price,Stock=r.Stock,InCart=inCart,Available=r.Available,Reviewed=reviewSet.Contains(r.BookId),
                    ReorderReason=!r.Available?"Sách không còn kinh doanh":r.Stock<=0?"Sách đã hết hàng":needed+inCart>r.Stock || needed+inCart>CartService.MaxQuantity?"Số lượng mua lại cùng giỏ hiện tại vượt tồn kho hoặc giới hạn":null}; }).ToList();
                return order;
            }
        }
        public IList<string> Reorder(long userId,long id,long[] selected) {
            var order=Get(userId,id); if(order==null) throw new OwnedResourceNotFoundException();
            if(!order.CanReorder) throw new InvalidOperationException("Đơn hàng không tồn tại hoặc không thể mua lại.");
            if(selected==null || selected.Length==0 || selected.Length>1000 || selected.Any(x=>x<=0)) throw new InvalidOperationException("Vui lòng chọn sản phẩm để mua lại.");
            var ids=selected.Distinct().ToArray(); var grouped=order.Items.GroupBy(x=>x.BookId).ToDictionary(x=>x.Key,x=>x.ToList());
            if(ids.Any(x=>!grouped.ContainsKey(x))) throw new InvalidOperationException("Sản phẩm không thuộc đơn hàng.");
            var results=new List<string>(); var cart=new CartService();
            foreach(var bookId in ids) { var lines=grouped[bookId]; var item=lines[0]; var title=item.Title ?? "Sách không còn thông tin";
                if(item.ReorderReason!=null) {results.Add(title+": "+item.ReorderReason+".");continue;}
                try {cart.Add(userId,bookId,checked(lines.Sum(x=>x.Quantity)));results.Add(title+": đã thêm vào giỏ.");}
                catch(InvalidOperationException ex) {results.Add(title+": "+ex.Message);}
                catch(OverflowException) {results.Add(title+": số lượng không hợp lệ.");}
            }
            return results;
        }
    }
}
