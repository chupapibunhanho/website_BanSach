using webstie_BanSach.Infrastructure;
using System;
using System.Linq;
using System.Transactions;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business.Customer {
    public sealed class OrderCancellationResult { public bool Cancelled {get;set;} public OrderEmailDetails Email {get;set;} }
    public sealed class OrderCancellationService {
        public OrderCancellationResult CancelCustomer(long userId,long orderId) {
            if(userId<=0 || orderId<=0) throw new InvalidOperationException("Đơn hàng không hợp lệ.");
            using(var tx=new TransactionScope(TransactionScopeOption.Required,new TransactionOptions {IsolationLevel=IsolationLevel.Serializable,Timeout=TimeSpan.FromSeconds(30)}))
            using(var db=new DatabaseDataContext()) {
                db.DeferredLoadingEnabled=false;
                db.Connection.Open();
                if(!db.ExecuteQuery<long>("SELECT u.UserId FROM dbo.Users u WITH (UPDLOCK,HOLDLOCK) JOIN dbo.Roles r ON r.RoleId=u.RoleId WHERE u.UserId={0} AND u.IsActive=1 AND UPPER(r.RoleName)='CUSTOMER'",userId).Any()) throw new InvalidOperationException("Tài khoản không còn hợp lệ.");
                // Same row and lock order as OrderMgmt_ctrl.Update. Recheck after a competing writer commits.
                var order = db.ExecuteQuery<Order>(@"SELECT * FROM dbo.Orders WITH (UPDLOCK,HOLDLOCK)
                    WHERE OrderId={0} AND UserId={1}", orderId, userId).SingleOrDefault();
                if (order == null) throw new OwnedResourceNotFoundException();
                if (order.StatusCode == "CANCELLED") {tx.Complete();return new OrderCancellationResult {Cancelled=false};}
                var methodName = db.PaymentMethods.Where(p => p.MethodId == order.PaymentMethodId && p.MethodCode == "COD")
                    .Select(p => p.MethodName).SingleOrDefault();
                if (order.StatusCode != "PENDING" || order.PaymentStatusCode != "UNPAID" || methodName == null)
                    throw new InvalidOperationException("Đơn không còn đủ điều kiện tự hủy. Vui lòng làm mới trang hoặc liên hệ cửa hàng.");

                if (db.ExecuteQuery<int>(@"SELECT TOP (1) 1 FROM dbo.Payments WITH (UPDLOCK,HOLDLOCK)
                    WHERE OrderId={0} AND (StatusCode<>'FAILED' OR PaidAtUtc IS NOT NULL)", orderId).Any())
                    throw new InvalidOperationException("Đơn có giao dịch thanh toán đang xử lý hoặc đã thu tiền; vui lòng liên hệ cửa hàng.");

                var items = db.OrderItems.Where(i => i.OrderId == orderId)
                    .Select(i => new { i.BookId, i.Quantity, i.UnitPrice, i.Book.Title }).ToList();
                Shared.OrderLedger.Cancel(db, order, userId, items.Select(i => (i.BookId, i.Quantity)));

                var email=new OrderEmailDetails {OrderCode=order.OrderCode,BuyerName=order.BuyerName,BuyerEmail=order.BuyerEmail,CreatedAtUtc=order.CreatedAtUtc,PaymentMethod=methodName,OrderStatus="Đã hủy",PaymentStatus="Chưa thanh toán",Subtotal=order.Subtotal,Discount=order.DiscountTotal,ShippingFee=order.ShippingFee,Lines=items.Select(i=>new OrderEmailLine {Title=i.Title,Quantity=i.Quantity,UnitPrice=i.UnitPrice}).ToList()};
                tx.Complete(); return new OrderCancellationResult {Cancelled=true,Email=email};
            }
        }
    }
}
