# -*- coding: utf-8 -*-
"""Order, admin and shared response DTOs."""

from .extras_a import dto


def build(m):
    # ------------------------------------------------------------ checkout / orders
    dto(m, "CheckoutRequest", [
        ("Name", "string"), ("Email", "string"), ("Phone", "string"),
        ("Address", "string"), ("PaymentMethodCode", "string"),
        ("CouponCode", "string?"), ("Note", "string?")],
        "POST /api/orders - shipping_fee & discount_total do server tự tính")
    dto(m, "OrderDto", [
        ("OrderId", "long"), ("OrderCode", "string"), ("BuyerName", "string"),
        ("BuyerEmail", "string"), ("BuyerPhone", "string?"), ("ShipAddress", "string"),
        ("StatusCode", "OrderStatus"), ("PaymentStatusCode", "OrderPaymentStatus"),
        ("Subtotal", "decimal"), ("DiscountTotal", "decimal"),
        ("ShippingFee", "decimal"), ("GrandTotal", "decimal"),
        ("CarrierName", "string?"), ("TrackingNumber", "string?"),
        ("CreatedAtUtc", "DateTime")], "Dòng danh sách đơn hàng")
    dto(m, "OrderItemDto", [
        ("OrderItemId", "long"), ("BookId", "long"), ("Title", "string"),
        ("CoverUrl", "string?"), ("ISBN13", "string"), ("Quantity", "int"),
        ("UnitPrice", "decimal"), ("LineTotal", "decimal")])
    dto(m, "OrderDetailDto", [
        ("Order", "OrderDto"), ("PaymentMethodName", "string"),
        ("ShipmentStatusCode", "ShipmentStatus?"),
        ("ShippedAtUtc", "DateTime?"), ("DeliveredAtUtc", "DateTime?"),
        ("CompletedAtUtc", "DateTime?"), ("Items", "List<OrderItemDto>")],
        "Chi tiết đơn hàng của tôi / admin")
    dto(m, "OrderStatusUpdateRequest", [("StatusCode", "OrderStatus")],
        "PATCH /api/admin/orders/{orderId}/status")
    dto(m, "CancelOrderRequest", [("Reason", "string?")],
        "POST .../cancellation")

    # ------------------------------------------------------------ paging / responses
    dto(m, "PagedResult<T>", [
        ("Data", "List<T>"), ("CurrentPage", "int"), ("TotalPages", "int"),
        ("TotalRecords", "int")], "Wrapper phân trang dùng chung cho các API admin")
    dto(m, "ApiResponse<T>", [
        ("ErrCode", "int"), ("ErrDesc", "string"), ("Data", "T")],
        "Hợp đồng JSON chuẩn {ErrCode, ErrDesc, Data}")
    dto(m, "FunctResult", [
        ("ErrCode", "int"), ("ErrDesc", "string"), ("Data", "object")],
        "ErrCode: 0 Empty | 1 Success | 2 Fail | 3 NotExist | 4 Existent | 5 NotLogin")

    # ------------------------------------------------------------ dashboard / reports
    dto(m, "DashboardSummaryDto", [
        ("TotalBooks", "int"), ("TotalUsers", "int"), ("TotalOrders", "int"),
        ("TotalRevenue", "decimal")], "Doanh thu chỉ cộng đơn PaymentStatusCode = PAID")
    dto(m, "OrdersByStatusDto", [("StatusCode", "OrderStatus"), ("Count", "int")])
    dto(m, "TopSellingBookDto", [
        ("BookId", "long"), ("BookTitle", "string"), ("BookCoverUrl", "string?"),
        ("TotalSold", "int"), ("TotalRevenue", "decimal")])
    dto(m, "LowStockBookDto", [
        ("BookId", "long"), ("Title", "string"), ("Stock", "int"),
        ("CategoryName", "string")], "Tồn kho < 5 và IsDeleted = false")
    dto(m, "RecentReviewDto", [
        ("BookTitle", "string"), ("UserName", "string"),
        ("Rating", "byte"), ("CreatedAtUtc", "DateTime")])
    dto(m, "RevenueReportDto", [
        ("TotalRevenue", "decimal"), ("TotalOrders", "int"),
        ("TotalProductsSold", "int"), ("AverageOrderValue", "decimal"),
        ("ChartData", "RevenueChartDto")],
        "Chỉ tính đơn COMPLETED, lọc theo CompletedAtUtc")
    dto(m, "RevenueChartDto", [
        ("Labels", "List<string>"), ("Values", "List<decimal>")])
    dto(m, "TopProductDto", [
        ("BookId", "long"), ("Title", "string"),
        ("TotalQuantity", "int"), ("TotalRevenue", "decimal")])

    # ------------------------------------------------------------ admin forms
    dto(m, "BookUpsertRequest", [
        ("BookId", "long?"), ("ISBN13", "string"), ("Title", "string"),
        ("Price", "decimal"), ("CategoryId", "int?"), ("PublisherId", "int?"),
        ("Stock", "int"), ("CoverUrl", "string?"), ("Description", "string?"),
        ("Active", "bool"), ("AuthorIds", "List<int>"), ("NewAuthors", "List<string>")],
        "POST/PUT /api/admin/books - gắn tác giả có sẵn hoặc tạo mới")
    dto(m, "CouponDto", [
        ("CouponId", "long"), ("Code", "string"), ("Type", "CouponType"),
        ("Value", "decimal"), ("IsActive", "bool"), ("MaxUses", "int?"),
        ("UsedCount", "int"), ("RemainingCount", "int?"), ("CreatedAtUtc", "DateTime")])
    dto(m, "CouponUpsertRequest", [
        ("CouponId", "long?"), ("Code", "string"), ("Type", "CouponType"),
        ("Value", "decimal"), ("IsActive", "bool"), ("MaxUses", "int?")],
        "MaxUses không nhỏ hơn UsedCount")
    dto(m, "PaymentMethodDto", [
        ("MethodId", "int"), ("MethodCode", "PaymentMethodCode"),
        ("MethodName", "string")])
    dto(m, "CustomerDto", [
        ("UserId", "long"), ("Email", "string"), ("FullName", "string"),
        ("RoleId", "int"), ("IsActive", "bool"), ("CreatedAtUtc", "DateTime")])
    dto(m, "CustomerUpsertRequest", [
        ("UserId", "long?"), ("Email", "string"), ("Password", "string?"),
        ("FullName", "string"), ("IsActive", "bool")])
    dto(m, "LookupDto", [("Id", "int"), ("Name", "string")],
        "Cặp Id/Name cho dropdown")
    dto(m, "LookupBundleDto", [
        ("Categories", "List<LookupDto>"), ("Publishers", "List<LookupDto>"),
        ("Authors", "List<LookupDto>")], "GET /api/admin/books/lookups")
    return m
