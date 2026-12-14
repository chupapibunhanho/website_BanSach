# -*- coding: utf-8 -*-
"""Additional services completing the business layer (23 services total)."""


def svc(m, name, ops, note=""):
    m.add_class(name, "Services", "service", note)
    for op in ops:
        m.add_op(name, op[0], op[1], op[2] if len(op) > 2 else [])


def build(m):
    # a few API-specific methods on imported services
    m.add_op("UserService", "updateProfile", "bool",
             [("userId", "long"), ("fullName", "string"), ("phone", "string")])
    m.add_op("UserService", "getByEmail", "User", [("email", "string")])
    m.add_op("ReviewService", "getMyReview", "ReviewDto",
             [("bookId", "long"), ("userId", "long")])
    m.add_op("ReviewService", "upsertMyReview", "bool",
             [("bookId", "long"), ("userId", "long"), ("request", "ReviewUpsertRequest")])
    m.add_op("ReviewService", "getRecent", "List<ReviewDto>", [("days", "int")])
    m.add_op("BookService", "getLookups", "LookupBundleDto")
    m.add_op("OrderService", "getMyOrders", "List<OrderDto>", [("userId", "long")])
    m.add_op("OrderService", "getMyOrder", "OrderDetailDto",
             [("userId", "long"), ("orderId", "long")])
    m.add_op("OrderService", "requestCancellation", "bool",
             [("userId", "long"), ("orderId", "long")])
    m.add_op("AuthService", "getCurrentUser", "User")

    svc(m, "PaymentMethodService", [
        ("getAll", "List<PaymentMethod>"),
        ("getById", "PaymentMethod", [("id", "int")]),
        ("create", "PaymentMethod", [("method", "PaymentMethod")]),
        ("update", "bool", [("method", "PaymentMethod")]),
        ("delete", "bool", [("id", "int")]),
    ], "CRUD phương thức thanh toán cho admin")

    svc(m, "DashboardService", [
        ("getSummary", "DashboardSummaryDto", [("days", "int")]),
        ("getOrdersByStatus", "List<OrdersByStatusDto>", [("days", "int")]),
        ("getTopSellingBooks", "List<TopSellingBookDto>",
         [("days", "int"), ("top", "int")]),
        ("getLowStockBooks", "List<LowStockBookDto>", [("threshold", "int")]),
        ("getRecentReviews", "List<RecentReviewDto>", [("days", "int")]),
    ], "Tổng hợp số liệu dashboard (doanh thu chỉ tính PAID)")

    svc(m, "ReportService", [
        ("getRevenue", "RevenueReportDto",
         [("fromDate", "DateTime?"), ("toDate", "DateTime?")]),
        ("getTopProducts", "List<TopProductDto>",
         [("fromDate", "DateTime?"), ("toDate", "DateTime?"), ("top", "int")]),
    ], "Báo cáo doanh thu chỉ tính đơn COMPLETED theo CompletedAtUtc")

    svc(m, "BookSearchService", [
        ("search", "PagedResult<BookListItemDto>", [("query", "BookListQuery")]),
        ("getSuggestions", "List<BookSearchSuggestionDto>",
         [("q", "string"), ("take", "int")]),
        ("getBestSellers", "List<BookListItemDto>", [("count", "int")]),
        ("getNewest", "List<BookListItemDto>", [("count", "int")]),
        ("getCategories", "List<CategoryDto>", [("count", "int")]),
        ("getRelatedBooks", "List<BookListItemDto>",
         [("bookId", "long"), ("count", "int")]),
    ], "Tìm kiếm, lọc, gợi ý, best-seller, sách mới cho trang khách")

    svc(m, "ShipmentService", [
        ("updateShipment", "bool", [("orderId", "long"), ("carrier", "string"),
                                    ("tracking", "string"), ("status", "ShipmentStatus")]),
        ("getTracking", "OrderDetailDto", [("orderId", "long")]),
        ("markDelivered", "bool", [("orderId", "long")]),
    ], "Cập nhật carrier/tracking và trạng thái giao hàng")

    svc(m, "FileStorageService", [
        ("uploadCover", "string", [("file", "Stream")]),
        ("deleteImage", "bool", [("url", "string")]),
        ("validateImage", "bool", [("fileName", "string")]),
    ], "Lưu ảnh bìa vào ~/Content/covers")

    svc(m, "EmailService", [
        ("sendOrderConfirmation", "void", [("order", "Order")]),
        ("sendPaymentReceipt", "void", [("payment", "Payment")]),
        ("sendPasswordReset", "void", [("email", "string"), ("newPassword", "string")]),
        ("sendShippingUpdate", "void", [("order", "Order")]),
    ], "Gửi email giao dịch (xác nhận đơn, biên lai, cấp lại mật khẩu)")

    svc(m, "AiContentService", [
        ("generateDescription", "string",
         [("title", "string"), ("authorNames", "string"), ("categoryName", "string")]),
        ("summarizeReviews", "string", [("bookId", "long")]),
        ("chat", "string", [("question", "string"), ("context", "string")]),
    ], "AI: sinh mô tả sách, tóm tắt đánh giá, trợ lý hỏi đáp - gọi GeminiClient")

    svc(m, "RecommendationService", [
        ("getRelatedBooks", "List<BookListItemDto>",
         [("bookId", "long"), ("count", "int")]),
        ("getForUser", "List<BookListItemDto>",
         [("userId", "long"), ("count", "int")]),
    ], "Gợi ý sách theo category/tác giả/lịch sử mua")

    svc(m, "NotificationService", [
        ("notifyOrderStatus", "void", [("order", "Order")]),
        ("notifyPayment", "void", [("payment", "Payment")]),
    ], "Thông báo trong ứng dụng / đẩy sang EmailService")

    svc(m, "SessionService", [
        ("setLogin", "void", [("user", "User")]),
        ("clear", "void"),
        ("getUserId", "long?"),
        ("getRole", "UserRole"),
        ("getCart", "Dictionary<long,int>"),
        ("saveCart", "void", [("cart", "Dictionary<long,int>")]),
    ], "Quản lý Session: login_acc, user_id, user_email, user_fullname, user_role")
    return m
