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
                if (order == null) throw new InvalidOperationException("Không tìm thấy đơn hàng.");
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
                if (!CheckoutInventory.Matches(order.OrderCode, userId, items.Select(i => (i.BookId, i.Quantity))))
                    throw new InvalidOperationException("Chưa xác minh được số lượng đã trừ kho. Vui lòng liên hệ cửa hàng.");

                // Count before changing status, while this locked order still consumes a slot.
                // Keep the redemption for the per-user limit. A failed transition rolls back the release.
                if (db.CouponRedemptions.Any(r => r.OrderId == orderId) &&
                    db.ExecuteCommand(@"UPDATE c SET UsedCount=UsedCount-1 FROM dbo.Coupons c
                        JOIN dbo.CouponRedemptions r ON r.CouponId=c.CouponId
                        WHERE r.OrderId={0} AND r.UserId={1} AND c.UsedCount>0
                        AND c.UsedCount >= (SELECT COUNT_BIG(*) FROM dbo.CouponRedemptions x
                            JOIN dbo.Orders o ON o.OrderId=x.OrderId
                            WHERE x.CouponId=c.CouponId AND o.StatusCode<>'CANCELLED')", orderId, userId) != 1)
                    throw new InvalidOperationException("Lượt dùng mã không khớp. Cần đối soát.");

                if (db.ExecuteCommand(@"UPDATE dbo.Orders SET StatusCode='CANCELLED', ShipmentStatusCode='NOT_REQUIRED'
                    WHERE OrderId={0} AND UserId={1} AND StatusCode='PENDING' AND PaymentStatusCode='UNPAID'
                    AND PaymentMethodId={2} AND ShippedAtUtc IS NULL AND DeliveredAtUtc IS NULL AND CompletedAtUtc IS NULL
                    AND (ShipmentStatusCode IS NULL OR ShipmentStatusCode IN ('PENDING','NOT_REQUIRED'))",
                    orderId, userId, order.PaymentMethodId.Value) != 1)
                    throw new InvalidOperationException("Đơn đã thay đổi hoặc đã bàn giao.");

                int restored = db.ExecuteCommand(@"UPDATE b SET Stock=b.Stock+q.Qty, UpdatedAtUtc=SYSUTCDATETIME()
                    FROM dbo.Books b JOIN (
                        SELECT BookId, SUM(CONVERT(bigint,Quantity)) Qty FROM dbo.OrderItems
                        WHERE OrderId={0} GROUP BY BookId
                    ) q ON q.BookId=b.BookId
                    WHERE q.Qty>0 AND b.Stock<=2147483647-q.Qty", orderId);
                if (restored != items.Select(i => i.BookId).Distinct().Count())
                    throw new InvalidOperationException("Không thể hoàn đủ số lượng sách.");

                var email=new OrderEmailDetails {OrderCode=order.OrderCode,BuyerName=order.BuyerName,BuyerEmail=order.BuyerEmail,CreatedAtUtc=order.CreatedAtUtc,PaymentMethod=methodName,OrderStatus="Đã hủy",PaymentStatus="Chưa thanh toán",Subtotal=order.Subtotal,Discount=order.DiscountTotal,ShippingFee=order.ShippingFee,Lines=items.Select(i=>new OrderEmailLine {Title=i.Title,Quantity=i.Quantity,UnitPrice=i.UnitPrice}).ToList()};
                tx.Complete(); return new OrderCancellationResult {Cancelled=true,Email=email};
            }
        }
    }
}
