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
                result.ErrCode = (int)EnumErrCode.Error;
                result.ErrDesc = "Có lỗi xảy ra khi lấy danh sách đơn hàng: " + ex.Message;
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
                result.ErrCode = (int)EnumErrCode.Error;
                result.ErrDesc = "Có lỗi xảy ra khi lấy thông tin đơn hàng: " + ex.Message;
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
                    result.Data = db.PaymentMethods.OrderBy(p => p.MethodName)
                        .Select(p => new OptionItemDto { Id = p.MethodId, Name = p.MethodName }).ToList();
                    result.ErrCode = (int)EnumErrCode.Success;
                    result.ErrDesc = "Lấy phương thức thanh toán thành công";
                }
            }
            catch (Exception ex)
            {
                result.ErrCode = (int)EnumErrCode.Error;
                result.ErrDesc = "Có lỗi xảy ra khi lấy phương thức thanh toán: " + ex.Message;
                result.Data = new List<OptionItemDto>();
            }
            return result;
        }

        public FunctResult<object> Update(long orderId, string statusCode, string paymentStatusCode, int? paymentMethodId, string carrierName, string trackingNumber, string shipmentStatusCode)
        {
            var result = new FunctResult<object>();
            try
            {
                statusCode = (statusCode ?? "").Trim().ToUpper();
                paymentStatusCode = (paymentStatusCode ?? "").Trim().ToUpper();
                carrierName = string.IsNullOrWhiteSpace(carrierName) ? null : carrierName.Trim();
                trackingNumber = string.IsNullOrWhiteSpace(trackingNumber) ? null : trackingNumber.Trim();
                shipmentStatusCode = string.IsNullOrWhiteSpace(shipmentStatusCode) ? null : shipmentStatusCode.Trim().ToUpper();

                if (orderId <= 0 || string.IsNullOrWhiteSpace(statusCode) || string.IsNullOrWhiteSpace(paymentStatusCode))
                {
                    result.ErrCode = (int)EnumErrCode.MissingInput;
                    result.ErrDesc = "Vui lòng chọn trạng thái đơn hàng và thanh toán";
                    return result;
                }

                var allowedStatus = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "PENDING", "CONFIRMED", "SHIPPING", "COMPLETED", "CANCELLED" };
                var allowedPay = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "UNPAID", "PAID", "REFUNDED", "FAILED" };
                if (!allowedStatus.Contains(statusCode)) { result.ErrCode = (int)EnumErrCode.InvalidInput; result.ErrDesc = "Trạng thái đơn hàng không hợp lệ"; return result; }
                if (!allowedPay.Contains(paymentStatusCode)) { result.ErrCode = (int)EnumErrCode.InvalidInput; result.ErrDesc = "Trạng thái thanh toán không hợp lệ"; return result; }

                using (var db = new DatabaseDataContext())
                {
                    var order = db.Orders.FirstOrDefault(o => o.OrderId == orderId);
                    if (order == null)
                    {
                        result.ErrCode = (int)EnumErrCode.NotExist;
                        result.ErrDesc = "Đơn hàng không tồn tại";
                        return result;
                    }

                    if (paymentMethodId.HasValue && paymentMethodId.Value > 0)
                    {
                        bool pmExists = db.PaymentMethods.Any(p => p.MethodId == paymentMethodId.Value);
                        if (!pmExists) { result.ErrCode = (int)EnumErrCode.InvalidInput; result.ErrDesc = "Phương thức thanh toán không hợp lệ"; return result; }
                        order.PaymentMethodId = paymentMethodId.Value;
                    }
                    else
                    {
                        order.PaymentMethodId = null;
                    }

                    order.StatusCode = statusCode;
                    order.PaymentStatusCode = paymentStatusCode;
                    order.CarrierName = carrierName;
                    order.TrackingNumber = trackingNumber;
                    order.ShipmentStatusCode = shipmentStatusCode;

                    var now = DateTime.UtcNow;
                    if (statusCode == "SHIPPING" && !order.ShippedAtUtc.HasValue) order.ShippedAtUtc = now;

                    if (statusCode == "COMPLETED")
                    {
                        if (!order.ShippedAtUtc.HasValue) order.ShippedAtUtc = now;
                        if (!order.DeliveredAtUtc.HasValue) order.DeliveredAtUtc = now;
                        if (!order.CompletedAtUtc.HasValue) order.CompletedAtUtc = now;
                    }
                    else if (statusCode == "CANCELLED")
                    {
                        if (!order.CompletedAtUtc.HasValue) order.CompletedAtUtc = now;
                    }
                    else
                    {
                        // Avoid violating DB CHECK constraints (e.g. CK_Orders_CompletedAt) when order is not completed/cancelled.
                        order.CompletedAtUtc = null;
                        if (statusCode == "PENDING" || statusCode == "CONFIRMED")
                        {
                            order.ShippedAtUtc = null;
                            order.DeliveredAtUtc = null;
                            order.ShipmentStatusCode = string.IsNullOrWhiteSpace(shipmentStatusCode) ? null : shipmentStatusCode;
                        }
                    }

                    db.SubmitChanges();
                    result.ErrCode = (int)EnumErrCode.Success;
                    result.ErrDesc = "Cập nhật đơn hàng thành công";
                    result.Data = new { order.OrderId };
                }
            }
            catch (Exception ex)
            {
                result.ErrCode = (int)EnumErrCode.Error;
                result.ErrDesc = "Có lỗi xảy ra khi cập nhật đơn hàng: " + ex.Message;
            }
            return result;
        }
    }
}
