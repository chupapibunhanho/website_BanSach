using System;
using System.Collections.Generic;
using System.Linq;
using webstie_BanSach.Models;

namespace webstie_BanSach.Business
{
    public class OrderMgmt_ctrl
    {
        private const int PageSize = 10;

        public class OrderListItemDto
        {
            public long OrderId { get; set; }
            public string OrderCode { get; set; }
            public string BuyerName { get; set; }
            public string BuyerEmail { get; set; }
            public string CreatedAtUtc { get; set; }
            public decimal GrandTotal { get; set; }
            public string StatusCode { get; set; }
            public string PaymentStatusCode { get; set; }
            public string PaymentMethodName { get; set; }
        }

        public class OrderPagedResult
        {
            public List<OrderListItemDto> Items { get; set; }
            public int CurrentPage { get; set; }
            public int Page => CurrentPage;
            public int PageSize => OrderMgmt_ctrl.PageSize;
            public int TotalPages { get; set; }
            public int TotalRecords { get; set; }
        }

        public class OrderItemDto
        {
            public long OrderItemId { get; set; }
            public long BookId { get; set; }
            public string ISBN13 { get; set; }
            public string Title { get; set; }
            public string CoverUrl { get; set; }
            public int Quantity { get; set; }
            public decimal UnitPrice { get; set; }
            public decimal LineTotal { get; set; }
        }

        public class OrderDetailDto
        {
            public bool InventoryRecorded { get; set; }
            public long OrderId { get; set; }
            public string OrderCode { get; set; }
            public long? UserId { get; set; }
            public string BuyerName { get; set; }
            public string BuyerEmail { get; set; }
            public string BuyerPhone { get; set; }
            public string ShipAddress { get; set; }
            public string StatusCode { get; set; }
            public string PaymentStatusCode { get; set; }
            public int? PaymentMethodId { get; set; }
            public string PaymentMethodName { get; set; }
            public decimal Subtotal { get; set; }
            public decimal DiscountTotal { get; set; }
            public decimal ShippingFee { get; set; }
            public decimal GrandTotal { get; set; }
            public string CarrierName { get; set; }
            public string TrackingNumber { get; set; }
            public string ShipmentStatusCode { get; set; }
            public string ShippedAtUtc { get; set; }
            public string DeliveredAtUtc { get; set; }
            public string CreatedAtUtc { get; set; }
            public string CompletedAtUtc { get; set; }
            public List<OrderItemDto> Items { get; set; }
        }

        public class OptionItemDto
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        private static string Fmt(DateTime? dt)
        {
            return dt.HasValue ? dt.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm") : "";
        }

        private class OrderQueryRow
        {
            public long OrderId { get; set; }
            public string OrderCode { get; set; }
            public string BuyerName { get; set; }
            public string BuyerEmail { get; set; }
            public string BuyerPhone { get; set; }
            public DateTime CreatedAtUtc { get; set; }
            public decimal? GrandTotal { get; set; }
            public string StatusCode { get; set; }
            public string PaymentStatusCode { get; set; }
            public string PaymentMethodName { get; set; }
        }

        public FunctResult<OrderPagedResult> GetPagedList(string keyword, string status, string paymentStatus, int page, string sortBy = "CreatedAtUtc", string sortDir = "desc")
        {
            var result = new FunctResult<OrderPagedResult>();
            try
            {
                using (var db = new DatabaseDataContext())
                {
                    var query = from o in db.Orders
                                join pm in db.PaymentMethods on o.PaymentMethodId equals pm.MethodId into pmj
                                from pm in pmj.DefaultIfEmpty()
                                select new OrderQueryRow
                                {
                                    OrderId = o.OrderId,
                                    OrderCode = o.OrderCode,
                                    BuyerName = o.BuyerName,
                                    BuyerEmail = o.BuyerEmail,
                                    BuyerPhone = o.BuyerPhone,
                                    CreatedAtUtc = o.CreatedAtUtc,
                                    GrandTotal = o.GrandTotal,
                                    StatusCode = o.StatusCode,
                                    PaymentStatusCode = o.PaymentStatusCode,
                                    PaymentMethodName = pm != null ? pm.MethodName : ""
                                };

                    if (!string.IsNullOrWhiteSpace(keyword))
                    {
                        string kw = keyword.Trim().ToLower();
                        query = query.Where(x =>
                            (x.OrderCode ?? "").ToLower().Contains(kw) ||
                            (x.BuyerName ?? "").ToLower().Contains(kw) ||
                            (x.BuyerEmail ?? "").ToLower().Contains(kw) ||
                            (x.BuyerPhone ?? "").ToLower().Contains(kw));
                    }

                    if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status.Trim(), "all", StringComparison.OrdinalIgnoreCase))
                    {
                        string st = status.Trim().ToUpper();
                        query = query.Where(x => x.StatusCode == st);
                    }

                    if (!string.IsNullOrWhiteSpace(paymentStatus) && !string.Equals(paymentStatus.Trim(), "all", StringComparison.OrdinalIgnoreCase))
                    {
                        string pst = paymentStatus.Trim().ToUpper();
                        query = query.Where(x => x.PaymentStatusCode == pst);
                    }

                    int totalRecords = query.Count();
                    int totalPages = (int)Math.Ceiling(totalRecords / (double)PageSize);
                    if (totalPages < 1) totalPages = 1;
                    if (page < 1) page = 1;
                    if (page > totalPages) page = totalPages;

                    bool asc = string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);
                    var s = (sortBy ?? "").Trim().ToLower();
                    IOrderedQueryable<OrderQueryRow> ordered;
                    switch (s)
                    {
                        case "orderid": ordered = asc ? query.OrderBy(x => x.OrderId) : query.OrderByDescending(x => x.OrderId); break;
                        case "ordercode": ordered = asc ? query.OrderBy(x => x.OrderCode).ThenByDescending(x => x.OrderId) : query.OrderByDescending(x => x.OrderCode).ThenByDescending(x => x.OrderId); break;
                        case "buyername": ordered = asc ? query.OrderBy(x => x.BuyerName).ThenByDescending(x => x.OrderId) : query.OrderByDescending(x => x.BuyerName).ThenByDescending(x => x.OrderId); break;
                        case "grandtotal": ordered = asc ? query.OrderBy(x => x.GrandTotal).ThenByDescending(x => x.OrderId) : query.OrderByDescending(x => x.GrandTotal).ThenByDescending(x => x.OrderId); break;
                        case "statuscode": ordered = asc ? query.OrderBy(x => x.StatusCode).ThenByDescending(x => x.OrderId) : query.OrderByDescending(x => x.StatusCode).ThenByDescending(x => x.OrderId); break;
                        case "paymentstatuscode": ordered = asc ? query.OrderBy(x => x.PaymentStatusCode).ThenByDescending(x => x.OrderId) : query.OrderByDescending(x => x.PaymentStatusCode).ThenByDescending(x => x.OrderId); break;
                        default: ordered = asc ? query.OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.OrderId) : query.OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.OrderId); break;
                    }

                    var raw = ordered.Skip((page - 1) * PageSize).Take(PageSize).ToList();
                    var items = raw.Select(x => new OrderListItemDto
                    {
                        OrderId = x.OrderId,
                        OrderCode = x.OrderCode ?? "",
                        BuyerName = x.BuyerName ?? "",
                        BuyerEmail = x.BuyerEmail ?? "",
                        CreatedAtUtc = x.CreatedAtUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm"),
                        GrandTotal = x.GrandTotal ?? 0m,
                        StatusCode = x.StatusCode ?? "",
                        PaymentStatusCode = x.PaymentStatusCode ?? "",
                        PaymentMethodName = x.PaymentMethodName ?? ""
                    }).ToList();

                    result.ErrCode = (int)EnumErrCode.Success;
                    result.ErrDesc = totalRecords > 0 ? "Lấy danh sách đơn hàng thành công" : "Không có dữ liệu";
                    result.Data = new OrderPagedResult { Items = items, CurrentPage = page, TotalPages = totalPages, TotalRecords = totalRecords };
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("OrderMgmt {0}", ex.GetType().Name);
                result.ErrCode = (int)EnumErrCode.Error;
                result.ErrDesc = "Có lỗi xảy ra khi lấy danh sách đơn hàng. Vui lòng tải lại và thử lại.";
                result.Data = new OrderPagedResult { Items = new List<OrderListItemDto>(), CurrentPage = 1, TotalPages = 1, TotalRecords = 0 };
            }
            return result;
        }

        public FunctResult<OrderDetailDto> GetInfo(long orderId)
        {
            var result = new FunctResult<OrderDetailDto>();
            try
            {
                using (var db = new DatabaseDataContext())
                {
                    var order = db.Orders.FirstOrDefault(o => o.OrderId == orderId);
                    if (order == null)
                    {
                        result.ErrCode = (int)EnumErrCode.NotExist;
                        result.ErrDesc = "Đơn hàng không tồn tại";
                        return result;
                    }

                    var pmName = order.PaymentMethodId.HasValue
                        ? db.PaymentMethods.Where(p => p.MethodId == order.PaymentMethodId.Value).Select(p => p.MethodName).FirstOrDefault()
                        : null;

                    var items = (from oi in db.OrderItems
                                 join b in db.Books on oi.BookId equals b.BookId into bj
                                 from b in bj.DefaultIfEmpty()
                                 where oi.OrderId == orderId
                                 orderby oi.OrderItemId
                                 select new
                                 {
                                     oi.OrderItemId,
                                     oi.BookId,
                                     ISBN13 = b != null ? b.ISBN13 : "",
                                     Title = b != null ? b.Title : "",
                                     CoverUrl = b != null ? b.CoverUrl : "",
                                     oi.Quantity,
                                     oi.UnitPrice
                                 }).ToList()
                                 .Select(x => new OrderItemDto
                                 {
                                     OrderItemId = x.OrderItemId,
                                     BookId = x.BookId,
                                     ISBN13 = x.ISBN13 ?? "",
                                     Title = x.Title ?? "",
                                     CoverUrl = x.CoverUrl ?? "",
                                     Quantity = x.Quantity,
                                     UnitPrice = x.UnitPrice,
                                     LineTotal = x.UnitPrice * x.Quantity
                                 }).ToList();

                    result.ErrCode = (int)EnumErrCode.Success;
                    result.ErrDesc = "Lấy thông tin đơn hàng thành công";
                    result.Data = new OrderDetailDto
                    {
                        InventoryRecorded = order.StatusCode != "CANCELLED" && Shared.OrderLedger.Matches(order, items.Select(i => (i.BookId, i.Quantity))),
                        OrderId = order.OrderId,
                        OrderCode = order.OrderCode,
                        UserId = order.UserId,
                        BuyerName = order.BuyerName,
                        BuyerEmail = order.BuyerEmail,
                        BuyerPhone = order.BuyerPhone,
                        ShipAddress = order.ShipAddress,
                        StatusCode = order.StatusCode,
                        PaymentStatusCode = order.PaymentStatusCode,
                        PaymentMethodId = order.PaymentMethodId,
                        PaymentMethodName = pmName ?? "",
                        Subtotal = order.Subtotal,
                        DiscountTotal = order.DiscountTotal,
                        ShippingFee = order.ShippingFee,
                        GrandTotal = order.GrandTotal ?? 0m,
                        CarrierName = order.CarrierName,
                        TrackingNumber = order.TrackingNumber,
                        ShipmentStatusCode = order.ShipmentStatusCode,
                        ShippedAtUtc = Fmt(order.ShippedAtUtc),
                        DeliveredAtUtc = Fmt(order.DeliveredAtUtc),
                        CreatedAtUtc = Fmt(order.CreatedAtUtc),
                        CompletedAtUtc = Fmt(order.CompletedAtUtc),
                        Items = items
                    };
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("OrderMgmt {0}", ex.GetType().Name);
                result.ErrCode = (int)EnumErrCode.Error;
                result.ErrDesc = "Có lỗi xảy ra khi lấy thông tin đơn hàng. Vui lòng tải lại và thử lại.";
            }
            return result;
        }

        public FunctResult<List<OptionItemDto>> GetPaymentMethods()
        {
            var result = new FunctResult<List<OptionItemDto>>();
            try
            {
                using (var db = new DatabaseDataContext())
                {
                    result.Data = db.PaymentMethods.Where(m => m.IsActive).OrderBy(m => m.MethodName)
                        .Select(m => new OptionItemDto { Id = m.MethodId, Name = m.MethodName }).ToList();
                    result.ErrCode = (int)EnumErrCode.Success;
                    result.ErrDesc = "Lấy phương thức thanh toán thành công";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("OrderMgmt {0}", ex.GetType().Name);
                result.ErrCode = (int)EnumErrCode.Error;
                result.ErrDesc = "Có lỗi xảy ra khi lấy phương thức thanh toán. Vui lòng tải lại và thử lại.";
                result.Data = new List<OptionItemDto>();
            }
            return result;
        }

        public static bool CanTransition(string current, string next)
        {
            switch (current)
            {
                case "PENDING": return next == "CONFIRMED" || next == "CANCELLED";
                case "CONFIRMED": return next == "PROCESSING" || next == "CANCELLED";
                case "PROCESSING": return next == "SHIPPING" || next == "CANCELLED";
                case "SHIPPING": return next == "COMPLETED";
                default: return false;
            }
        }

        public FunctResult<object> Update(long orderId, string expectedStatus, string statusCode,
            string carrierName, string trackingNumber, string reason)
        {
            var result = new FunctResult<object>();
            try
            {
                var next = (statusCode ?? "").Trim().ToUpperInvariant();
                using (var tx = new System.Transactions.TransactionScope())
                using (var db = new DatabaseDataContext())
                {
                    db.Connection.Open();
                    var order = db.ExecuteQuery<Order>("SELECT * FROM dbo.Orders WITH (UPDLOCK,HOLDLOCK) WHERE OrderId={0}",orderId).SingleOrDefault();
                    if (order == null) throw new InvalidOperationException("Đơn hàng không tồn tại.");
                    string previous = order.StatusCode.ToUpperInvariant();
                    if (previous != expectedStatus || !CanTransition(previous,next))
                        throw new InvalidOperationException("Trạng thái không hợp lệ hoặc đã thay đổi. Hãy tải lại đơn.");
                    var payments = db.ExecuteQuery<Payment>(@"SELECT * FROM dbo.Payments WITH (UPDLOCK,HOLDLOCK)
                        WHERE OrderId={0}",orderId).ToList();
                    if (payments.Any(p => p.StatusCode == "PENDING" || p.StatusCode == "REFUNDED" ||
                        (p.StatusCode == "FAILED" && p.PaidAtUtc.HasValue)))
                        throw new InvalidOperationException("Cần đối soát giao dịch trước khi xử lý.");
                    var paid = payments.Where(p => p.StatusCode == "PAID").ToList();
                    bool collected = paid.Count > 0 && paid.All(p => p.PaidAtUtc.HasValue && p.Currency == "VND")
                        && paid.Sum(p => p.Amount) == order.GrandTotal;
                    bool cod = db.PaymentMethods.Any(m => m.MethodId == order.PaymentMethodId && m.MethodCode == "COD");
                    bool reconcileCod = next == "COMPLETED" && cod && collected && order.PaymentStatusCode == "UNPAID"
                        && paid.All(p => p.PaymentMethodId == order.PaymentMethodId);
                    if ((!reconcileCod && collected != (order.PaymentStatusCode == "PAID")) || (paid.Count > 0 && !collected)
                        || order.PaymentStatusCode == "REFUNDED" || order.PaymentStatusCode == "PENDING")
                        throw new InvalidOperationException("Số tiền hoặc trạng thái thanh toán chưa khớp. Cần đối soát.");
                    var items = db.OrderItems.Where(i => i.OrderId == orderId)
                        .Select(i => new { i.BookId, i.Quantity }).ToList();
                    var lines = items.Select(i => (i.BookId, i.Quantity));
                    if (next == "CANCELLED")
                    {
                        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
                            throw new InvalidOperationException("Vui lòng nhập lý do hủy (tối đa 500 ký tự).");
                        if (collected || order.PaymentStatusCode != "UNPAID")
                            throw new InvalidOperationException("Cần đối soát và ghi nhận yêu cầu hoàn tiền trước khi hủy.");
                        AdminAudit.RecordCancellation(orderId, previous, reason.Trim());
                        Shared.OrderLedger.Cancel(db, order, order.UserId.GetValueOrDefault(), lines);
                    }
                    else
                    {
                        if (!Shared.OrderLedger.Matches(order, lines))
                            throw new InvalidOperationException("Đơn cũ chưa có bằng chứng trừ kho. Cần đối soát.");
                        if (!collected && (!cod || order.PaymentStatusCode != "UNPAID" || next == "COMPLETED"))
                            throw new InvalidOperationException("Chưa có chứng từ thanh toán đủ tiền.");
                        if (next == "SHIPPING")
                        {
                            if (string.IsNullOrWhiteSpace(carrierName) || string.IsNullOrWhiteSpace(trackingNumber))
                                throw new InvalidOperationException("Vui lòng nhập đơn vị vận chuyển và mã vận đơn.");
                            db.ExecuteCommand(@"UPDATE dbo.Orders SET CarrierName={1},TrackingNumber={2},
                                ShippedAtUtc=SYSUTCDATETIME(),ShipmentStatusCode='IN_TRANSIT' WHERE OrderId={0}",
                                orderId,carrierName.Trim(),trackingNumber.Trim());
                        }
                        if (next == "COMPLETED")
                        {
                            if (order.ShippedAtUtc == null || order.ShipmentStatusCode != "IN_TRANSIT")
                                throw new InvalidOperationException("Đơn chưa bàn giao hoặc giao không thành công.");
                            db.ExecuteCommand(@"UPDATE dbo.Orders SET DeliveredAtUtc=SYSUTCDATETIME(),
                                ShipmentStatusCode='DELIVERED',PaymentStatusCode='PAID' WHERE OrderId={0}",orderId);
                        }
                        if (db.ExecuteCommand(@"UPDATE dbo.Orders SET StatusCode={1},
                            CompletedAtUtc=CASE WHEN {1}='COMPLETED' THEN SYSUTCDATETIME() ELSE NULL END
                            WHERE OrderId={0} AND StatusCode={2}",orderId,next,previous) != 1)
                            throw new InvalidOperationException("Đơn đã thay đổi.");
                    }
                    tx.Complete();
                }
                result.ErrCode = (int)EnumErrCode.Success;
                result.ErrDesc = "Cập nhật đơn hàng thành công";
                result.Data = new { OrderId=orderId };
            }
            catch (InvalidOperationException ex)
            {
                result.ErrCode = (int)EnumErrCode.InvalidInput;
                result.ErrDesc = ex.Message;
            }
            catch (Exception)
            {
                result.ErrCode = (int)EnumErrCode.Error;
                result.ErrDesc = "Không thể cập nhật. Vui lòng tải lại đơn và kiểm tra mã vận đơn.";
            }
            return result;
        }
    }
}
