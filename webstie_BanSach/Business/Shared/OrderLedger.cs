using System;
using System.Linq;
using System.Transactions;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business.Shared
{
    // All writes participate in the caller's transaction. Never infer a debit from an old OrderItem.
    internal static class OrderLedger
    {
        internal static void RequireApplicationLedger(DatabaseDataContext db)
        {
            if (Transaction.Current == null) throw new InvalidOperationException("Thiếu giao dịch xử lý đơn.");
            const string sql = @"SELECT CASE WHEN HAS_PERMS_BY_NAME(DB_NAME(),'DATABASE','VIEW DEFINITION')=1
                AND NOT EXISTS (SELECT 1 FROM sys.triggers WHERE is_disabled=0 AND parent_id IN
                (OBJECT_ID('dbo.Orders'),OBJECT_ID('dbo.OrderItems'),OBJECT_ID('dbo.CouponRedemptions'),
                 OBJECT_ID('dbo.Books'),OBJECT_ID('dbo.Coupons'))) THEN 1 ELSE 0 END";
            if (db.ExecuteQuery<int>(sql).Single() != 1)
                throw new InvalidOperationException("Cần kiểm tra quyền đọc metadata và trigger trước khi thay đổi tồn kho.");
        }

        internal static void Debit(DatabaseDataContext db, long orderId)
        {
            const string sql = @"INSERT dbo.StockMovement(OrderId,BookId,Movement,Quantity)
                SELECT OrderId,BookId,'DEBIT',SUM(Quantity) FROM dbo.OrderItems
                WHERE OrderId={0} GROUP BY OrderId,BookId";
            int lines = db.ExecuteCommand(sql,orderId);
            if (lines < 1 || db.ExecuteCommand(@"UPDATE b SET Stock=b.Stock-m.Quantity,UpdatedAtUtc=SYSUTCDATETIME()
                FROM dbo.Books b JOIN dbo.StockMovement m ON m.BookId=b.BookId
                WHERE m.OrderId={0} AND m.Movement='DEBIT' AND b.Stock>=m.Quantity
                AND b.Active=1 AND b.IsDeleted=0",orderId) != lines)
                throw new InvalidOperationException("Không đủ tồn kho. Vui lòng kiểm tra lại giỏ hàng.");
        }

        // Match all order lines, including repeated book IDs, before accepting a replay or releasing stock.
        internal static bool HasExactDebit(DatabaseDataContext db, long id)
        {
            const string sql = @"WITH ordered AS (
                SELECT BookId, SUM(CONVERT(bigint,Quantity)) AS Qty FROM dbo.OrderItems
                WHERE OrderId={0} GROUP BY BookId
            ), debited AS (
                SELECT BookId, Quantity AS Qty FROM dbo.StockMovement WHERE OrderId={0} AND Movement='DEBIT'
            )
            SELECT CASE WHEN EXISTS (SELECT 1 FROM ordered) AND NOT EXISTS (
                SELECT 1 FROM ordered o FULL JOIN debited d ON o.BookId=d.BookId
                WHERE o.Qty IS NULL OR d.Qty IS NULL OR o.Qty<>d.Qty
            ) AND NOT EXISTS (SELECT 1 FROM dbo.StockMovement WHERE OrderId={0} AND Movement='RELEASE')
            THEN 1 ELSE 0 END";
            return db.ExecuteQuery<int>(sql, id).Single() == 1;
        }

        internal static bool HasDebit(DatabaseDataContext db, long id)
        {
            return db.ExecuteQuery<int>(@"SELECT COUNT(*) FROM dbo.StockMovement
                WHERE OrderId={0} AND Movement='DEBIT'",id).Single() > 0;
        }

        internal static void Cancel(DatabaseDataContext db, long id, string previous, string reason)
        {
            RequireApplicationLedger(db);
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
                throw new InvalidOperationException("Vui lòng nhập lý do hủy (tối đa 500 ký tự).");
            if (!HasExactDebit(db, id))
                throw new InvalidOperationException("Số lượng trừ kho không khớp đơn hoặc đã hoàn kho. Cần đối soát trước khi hủy.");
            if (db.ExecuteCommand(@"UPDATE dbo.Orders SET StatusCode='CANCELLED',CompletedAtUtc=NULL,
                ShipmentStatusCode='NOT_REQUIRED' WHERE OrderId={0} AND StatusCode={1}
                AND StatusCode IN ('PENDING','CONFIRMED','PROCESSING') AND ShippedAtUtc IS NULL
                AND DeliveredAtUtc IS NULL AND (ShipmentStatusCode IS NULL OR ShipmentStatusCode IN ('PENDING','NOT_REQUIRED'))",
                id,previous) != 1) throw new InvalidOperationException("Đơn đã thay đổi hoặc đã bàn giao.");
            db.ExecuteCommand(@"INSERT dbo.OrderDecision(OrderId,Reason,PreviousStatus) VALUES({0},{1},{2})",id,reason.Trim(),previous);
            int count = db.ExecuteCommand(@"INSERT dbo.StockMovement(OrderId,BookId,Movement,Quantity)
                SELECT OrderId,BookId,'RELEASE',Quantity FROM dbo.StockMovement
                WHERE OrderId={0} AND Movement='DEBIT'",id);
            if (count == 0) throw new InvalidOperationException("Đơn cũ chưa có bằng chứng trừ kho. Cần đối soát trước khi hủy.");
            if (db.ExecuteCommand(@"UPDATE b SET Stock=b.Stock+m.Quantity, UpdatedAtUtc=SYSUTCDATETIME()
                FROM dbo.Books b JOIN dbo.StockMovement m ON m.BookId=b.BookId
                WHERE m.OrderId={0} AND m.Movement='RELEASE' AND b.Stock<=2147483647-m.Quantity",id) != count)
                throw new InvalidOperationException("Không thể hoàn đủ số lượng sách.");
            int released = db.ExecuteCommand(@"UPDATE dbo.CouponRedemptions SET ReleasedAt=SYSUTCDATETIME()
                WHERE OrderId={0} AND ReleasedAt IS NULL",id);
            if (released > 0 && db.ExecuteCommand(@"UPDATE c SET UsedCount=UsedCount-1
                FROM dbo.Coupons c JOIN dbo.CouponRedemptions r ON r.CouponId=c.CouponId
                WHERE r.OrderId={0} AND c.UsedCount>0",id) != released)
                throw new InvalidOperationException("Lượt dùng mã không khớp. Cần đối soát.");
            db.ExecuteCommand(@"INSERT dbo.RefundRequest(PaymentId,Amount)
                SELECT p.PaymentId,p.Amount FROM dbo.Payments p WHERE p.OrderId={0} AND p.StatusCode='PAID'
                AND p.PaidAtUtc IS NOT NULL AND NOT EXISTS
                (SELECT 1 FROM dbo.RefundRequest f WHERE f.PaymentId=p.PaymentId)",id);
        }
    }
}
