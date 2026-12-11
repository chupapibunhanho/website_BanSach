using System;
using System.Linq;
using System.Transactions;
using webstie_BanSach.Models;

namespace webstie_BanSach.Services {
    public sealed class OrderCancellationResult { public bool Cancelled {get;set;} public OrderEmailDetails Email {get;set;} }
    public sealed class OrderCancellationService {
        public OrderCancellationResult CancelCustomer(long userId,long orderId) {
            if(userId<=0 || orderId<=0) throw new InvalidOperationException("Đơn hàng không hợp lệ.");
            using(var tx=new TransactionScope(TransactionScopeOption.Required,new TransactionOptions {IsolationLevel=IsolationLevel.Serializable,Timeout=TimeSpan.FromSeconds(30)}))
            using(var db=new DatabaseDataContext()) {
                db.DeferredLoadingEnabled=false;
                db.Connection.Open();
                if(!db.ExecuteQuery<long>("SELECT u.UserId FROM dbo.Users u WITH (UPDLOCK,HOLDLOCK) JOIN dbo.Roles r ON r.RoleId=u.RoleId WHERE u.UserId={0} AND u.IsActive=1 AND UPPER(r.RoleName)='CUSTOMER'",userId).Any()) throw new InvalidOperationException("Tài khoản không còn hợp lệ.");
                var locked=db.ExecuteQuery<long>("SELECT OrderId FROM dbo.Orders WITH (UPDLOCK,HOLDLOCK) WHERE OrderId={0} AND UserId={1}",orderId,userId).ToList();
                if(locked.Count!=1) throw new InvalidOperationException("Không tìm thấy đơn hàng.");
                var order=(from o in db.Orders join p in db.PaymentMethods on o.PaymentMethodId equals (int?)p.MethodId into methods from p in methods.DefaultIfEmpty()
                           where o.OrderId==orderId && o.UserId==userId select new {o.OrderId,o.OrderCode,o.BuyerName,o.BuyerEmail,o.StatusCode,o.PaymentStatusCode,o.CreatedAtUtc,o.Subtotal,o.DiscountTotal,o.ShippingFee,MethodCode=p==null?null:p.MethodCode,MethodName=p==null?null:p.MethodName}).Single();
                if(order.StatusCode=="CANCELLED") {tx.Complete();return new OrderCancellationResult {Cancelled=false};}
                if(order.StatusCode!="PENDING" || order.PaymentStatusCode!="UNPAID" || !string.Equals(order.MethodCode,"COD",StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Đơn không còn đủ điều kiện tự hủy. Vui lòng làm mới trang hoặc liên hệ cửa hàng.");
                // A failed attempt with no paid timestamp is not a collected or pending payment.
                db.ExecuteQuery<long>("SELECT PaymentId FROM dbo.Payments WITH (UPDLOCK,HOLDLOCK) WHERE OrderId={0}",orderId).ToList();
                if(db.Payments.Any(p=>p.OrderId==orderId && (p.StatusCode!="FAILED" || p.PaidAtUtc!=null))) throw new InvalidOperationException("Đơn có giao dịch thanh toán đang xử lý hoặc đã thu tiền; vui lòng liên hệ cửa hàng.");
                var items=(from i in db.OrderItems join b in db.Books on i.BookId equals b.BookId where i.OrderId==orderId select new {i.BookId,i.Quantity,i.UnitPrice,b.Title}).ToList();
                if(items.Count==0 || items.Count!=db.OrderItems.Count(i=>i.OrderId==orderId) || items.Any(x=>x.Quantity<=0)) throw new InvalidOperationException("Dữ liệu sản phẩm của đơn không hợp lệ. Vui lòng liên hệ cửa hàng.");
                var grouped=items.GroupBy(x=>x.BookId).Select(g=>new {BookId=g.Key,Quantity=g.Sum(x=>(long)x.Quantity)}).OrderBy(x=>x.BookId).ToList();
                if(grouped.Any(x=>x.Quantity<=0 || x.Quantity>int.MaxValue)) throw new InvalidOperationException("Số lượng của đơn không hợp lệ.");
                var changed=db.ExecuteCommand("UPDATE dbo.Orders SET StatusCode='CANCELLED' WHERE OrderId={0} AND UserId={1} AND StatusCode='PENDING' AND PaymentStatusCode='UNPAID' AND EXISTS (SELECT 1 FROM dbo.PaymentMethods p WHERE p.MethodId=Orders.PaymentMethodId AND UPPER(p.MethodCode)='COD')",orderId,userId);
                if(changed!=1) throw new InvalidOperationException("Đơn không còn đủ điều kiện tự hủy. Vui lòng làm mới trang.");
                foreach(var item in grouped) {
                    var count=(int)item.Quantity;
                    var updated=db.ExecuteCommand("UPDATE dbo.Books SET Stock=Stock+{0}, UpdatedAtUtc=SYSUTCDATETIME() WHERE BookId={1} AND Stock<=2147483647-{0}",count,item.BookId);
                    if(updated!=1) throw new InvalidOperationException("Không thể hoàn lại tồn kho. Vui lòng liên hệ cửa hàng.");
                }
                var email=new OrderEmailDetails {OrderCode=order.OrderCode,BuyerName=order.BuyerName,BuyerEmail=order.BuyerEmail,CreatedAtUtc=order.CreatedAtUtc,PaymentMethod=order.MethodName,OrderStatus="Đã hủy",PaymentStatus="Chưa thanh toán",Subtotal=order.Subtotal,Discount=order.DiscountTotal,ShippingFee=order.ShippingFee,Lines=items.Select(i=>new OrderEmailLine {Title=i.Title,Quantity=i.Quantity,UnitPrice=i.UnitPrice}).ToList()};
                tx.Complete(); return new OrderCancellationResult {Cancelled=true,Email=email};
            }
        }
    }
}
