using System;
using System.Collections.Generic;
using System.Linq;
using System.Transactions;
using webstie_BanSach.Business.Customer;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business.Shared
{
    internal static class OrderLedger
    {
        // T1 uses 0 for guest checkout. Legacy codes still require reconciliation.
        internal static bool Matches(Order order, IEnumerable<(long BookId, int Quantity)> lines)
        {
            return CheckoutInventory.Matches(order.OrderCode, order.UserId.GetValueOrDefault(), lines);
        }

        // Both callers hold UPDLOCK, HOLDLOCK on the order and have checked its payments.
        internal static void Cancel(DatabaseDataContext db, Order order, long userId,
            IEnumerable<(long BookId, int Quantity)> lines)
        {
            if (Transaction.Current == null || order.UserId.GetValueOrDefault() != userId || !Matches(order, lines))
                throw new InvalidOperationException("Không thể xác nhận giao dịch hủy đơn.");
            var id = order.OrderId;
            if (db.ExecuteCommand(@"UPDATE dbo.Orders SET StatusCode='CANCELLED', ShipmentStatusCode='NOT_REQUIRED'
                WHERE OrderId={0} AND ((UserId IS NULL AND {1}=0) OR UserId={1})
                AND StatusCode={2} AND PaymentStatusCode='UNPAID'
                AND StatusCode IN ('PENDING','CONFIRMED','PROCESSING')
                AND ShippedAtUtc IS NULL AND DeliveredAtUtc IS NULL AND CompletedAtUtc IS NULL
                AND (ShipmentStatusCode IS NULL OR ShipmentStatusCode IN ('PENDING','NOT_REQUIRED'))",
                id, userId, order.StatusCode) != 1)
                throw new InvalidOperationException("Đơn đã thay đổi hoặc đã bàn giao.");

            int restored = db.ExecuteCommand(@"UPDATE b SET Stock=b.Stock+q.Qty, UpdatedAtUtc=SYSUTCDATETIME()
                FROM dbo.Books b JOIN (
                    SELECT BookId, SUM(CONVERT(bigint,Quantity)) Qty FROM dbo.OrderItems
                    WHERE OrderId={0} GROUP BY BookId
                ) q ON q.BookId=b.BookId
                WHERE q.Qty>0 AND b.Stock<=2147483647-q.Qty", id);
            if (restored != lines.Select(i => i.BookId).Distinct().Count())
                throw new InvalidOperationException("Không thể hoàn đủ số lượng sách.");

            // One redemption per order. UPDATE preserves the per-user unique key and never fires INSERT/DELETE.
            if (!db.CouponRedemptions.Any(r => r.OrderId == id)) return;
            if (db.ExecuteCommand(@"UPDATE c SET UsedCount=UsedCount-1 FROM dbo.Coupons c
                JOIN dbo.CouponRedemptions r ON r.CouponId=c.CouponId
                WHERE r.OrderId={0} AND r.UserId={1} AND r.ReleasedAt IS NULL
                AND c.UsedCount > (SELECT COUNT_BIG(*) FROM dbo.CouponRedemptions x
                    JOIN dbo.Orders o ON o.OrderId=x.OrderId
                    WHERE x.CouponId=c.CouponId AND x.ReleasedAt IS NULL AND o.StatusCode<>'CANCELLED')", id, userId) != 1
                || db.ExecuteCommand(@"UPDATE dbo.CouponRedemptions SET ReleasedAt=SYSUTCDATETIME()
                    WHERE OrderId={0} AND UserId={1} AND ReleasedAt IS NULL", id, userId) != 1)
                throw new InvalidOperationException("Lượt dùng mã không khớp. Cần đối soát.");
        }
    }
}
