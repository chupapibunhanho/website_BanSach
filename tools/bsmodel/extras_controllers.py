# -*- coding: utf-8 -*-
"""Presentation layer: 19 controllers covering the 80 APIs."""


def ctrl(m, name, route, ops, note=""):
    m.add_class(name, "Controllers", "controller", note or ("Route: " + route))
    for op in ops:
        m.add_op(name, op[0], "IActionResult", op[1] if len(op) > 1 else [])


def build(m):
    ctrl(m, "AccountController", "/api/accounts, /api/auth", [
        ("Register", [("request", "RegisterRequest")]),
        ("Login", [("request", "LoginRequest")]),
        ("Logout", []),
        ("RequestPasswordReset", [("request", "ForgotPasswordRequest")]),
    ], "Route: /api/accounts/*, /api/auth/* (4 API)")

    ctrl(m, "ProfileController", "/api/me", [
        ("ChangePassword", [("request", "ChangePasswordRequest")]),
        ("UpdateProfile", [("request", "UpdateProfileRequest")]),
        ("GetAddresses", []),
        ("AddAddress", [("request", "AddressRequest")]),
        ("UpdateAddress", [("addressId", "long"), ("request", "AddressRequest")]),
        ("DeleteAddress", [("addressId", "long")]),
        ("SetDefaultAddress", [("addressId", "long")]),
    ], "Route: /api/me/* (6 API: password, profile, addresses)")

    ctrl(m, "BookController", "/api/books", [
        ("GetBooks", [("query", "BookListQuery")]),
        ("GetSearchSuggestions", [("q", "string"), ("take", "int")]),
        ("GetMyReview", [("bookId", "long")]),
        ("UpsertMyReview", [("bookId", "long"), ("request", "ReviewUpsertRequest")]),
    ], "Route: /api/books/* - danh sách, autocomplete, review của tôi")

    ctrl(m, "HomeController", "/api/home", [
        ("GetBestsellers", [("count", "int")]),
        ("GetNewestBooks", [("count", "int")]),
        ("GetCategories", [("count", "int")]),
    ], "Route: /api/home/* - partial view cho trang chủ")

    ctrl(m, "WishlistController", "/api/me/wishlist", [
        ("GetWishlist", []),
        ("AddToWishlist", [("bookId", "long")]),
        ("RemoveFromWishlist", [("bookId", "long")]),
    ], "Route: /api/me/wishlist - PUT thêm, DELETE bỏ, GET ids")

    ctrl(m, "CartController", "/api/cart", [
        ("GetCart", []),
        ("AddItem", [("request", "AddCartItemRequest")]),
        ("UpdateItem", [("bookId", "long"), ("request", "UpdateCartItemRequest")]),
        ("RemoveItem", [("bookId", "long")]),
        ("ApplyCoupon", [("request", "ApplyCouponRequest")]),
        ("RemoveCoupon", []),
        ("GetDiscount", []),
    ], "Route: /api/cart/* - giỏ hàng lưu Session")

    ctrl(m, "CheckoutController", "/api/orders", [
        ("Checkout", [("request", "CheckoutRequest")]),
        ("VnPayReturn", [("query", "string")]),
        ("MoMoCallback", [("payload", "string")]),
    ], "Route: POST /api/orders + callback VNPAY/MOMO")

    ctrl(m, "MyOrderController", "/api/me/orders", [
        ("GetMyOrders", []),
        ("GetMyOrder", [("orderId", "long")]),
        ("RequestCancellation", [("orderId", "long")]),
    ], "Route: /api/me/orders/* - chỉ truy cập đơn của chính mình")

    ctrl(m, "AdminBookController", "/api/admin/books", [
        ("GetList", [("q", "string"), ("page", "int"), ("pageSize", "int")]),
        ("GetById", [("bookId", "long")]),
        ("GetLookups", []),
        ("Create", [("request", "BookUpsertRequest")]),
        ("Update", [("bookId", "long"), ("request", "BookUpsertRequest")]),
        ("Delete", [("bookId", "long")]),
        ("UploadCover", [("bookId", "long"), ("file", "Stream")]),
    ], "Route: /api/admin/books/* (7 API)")

    ctrl(m, "AdminCategoryController", "/api/admin/categories", [
        ("GetList", [("q", "string"), ("page", "int"), ("pageSize", "int")]),
        ("GetById", [("categoryId", "int")]),
        ("Create", [("request", "CategoryDto")]),
        ("Update", [("categoryId", "int"), ("request", "CategoryDto")]),
        ("Delete", [("categoryId", "int")]),
    ], "Route: /api/admin/categories/* (5 API)")

    ctrl(m, "AdminAuthorController", "/api/admin/authors", [
        ("GetList", [("q", "string"), ("page", "int"), ("pageSize", "int")]),
        ("GetById", [("authorId", "int")]),
        ("Create", [("request", "AuthorDto")]),
        ("Update", [("authorId", "int"), ("request", "AuthorDto")]),
        ("Delete", [("authorId", "int")]),
    ], "Route: /api/admin/authors/* (5 API)")

    ctrl(m, "AdminPublisherController", "/api/admin/publishers", [
        ("GetList", [("q", "string"), ("page", "int"), ("pageSize", "int")]),
        ("GetById", [("publisherId", "int")]),
        ("Create", [("request", "PublisherDto")]),
        ("Update", [("publisherId", "int"), ("request", "PublisherDto")]),
        ("Delete", [("publisherId", "int")]),
    ], "Route: /api/admin/publishers/* (5 API)")

    ctrl(m, "AdminCustomerController", "/api/admin/customers", [
        ("GetList", [("q", "string"), ("page", "int"), ("pageSize", "int")]),
        ("GetById", [("userId", "long")]),
        ("Create", [("request", "CustomerUpsertRequest")]),
        ("Update", [("userId", "long"), ("request", "CustomerUpsertRequest")]),
        ("Delete", [("userId", "long")]),
    ], "Route: /api/admin/customers/* - DELETE = khóa tài khoản (5 API)")

    ctrl(m, "AdminCouponController", "/api/admin/coupons", [
        ("GetList", [("q", "string"), ("page", "int"), ("pageSize", "int")]),
        ("GetById", [("couponId", "long")]),
        ("Create", [("request", "CouponUpsertRequest")]),
        ("Update", [("couponId", "long"), ("request", "CouponUpsertRequest")]),
        ("Delete", [("couponId", "long")]),
    ], "Route: /api/admin/coupons/* (5 API)")

    ctrl(m, "AdminPaymentMethodController", "/api/admin/payment-methods", [
        ("GetList", [("q", "string"), ("page", "int"), ("pageSize", "int")]),
        ("GetById", [("methodId", "int")]),
        ("Create", [("request", "PaymentMethodDto")]),
        ("Update", [("methodId", "int"), ("request", "PaymentMethodDto")]),
        ("Delete", [("methodId", "int")]),
    ], "Route: /api/admin/payment-methods/* (5 API)")

    ctrl(m, "AdminOrderController", "/api/admin/orders", [
        ("GetList", [("orderCode", "string"), ("status", "OrderStatus?"),
                     ("page", "int"), ("pageSize", "int")]),
        ("GetById", [("orderId", "long")]),
        ("UpdateStatus", [("orderId", "long"), ("request", "OrderStatusUpdateRequest")]),
        ("Cancel", [("orderId", "long")]),
    ], "Route: /api/admin/orders/* - kiểm soát chuyển trạng thái (4 API)")

    ctrl(m, "AdminReviewController", "/api/admin/reviews", [
        ("GetList", [("keyword", "string"), ("page", "int")]),
        ("GetByBook", [("bookId", "long"), ("keyword", "string"), ("page", "int")]),
        ("Delete", [("reviewId", "long")]),
    ], "Route: /api/admin/reviews/* - xóa mềm (3 API)")

    ctrl(m, "DashboardController", "/api/admin/dashboard", [
        ("GetSummary", [("days", "int")]),
        ("GetOrdersByStatus", [("days", "int")]),
        ("GetTopSellingBooks", [("days", "int")]),
        ("GetLowStockBooks", []),
        ("GetRecentReviews", [("days", "int")]),
    ], "Route: /api/admin/dashboard/* (5 API)")

    ctrl(m, "ReportController", "/api/admin/reports", [
        ("GetRevenue", [("fromDate", "DateTime?"), ("toDate", "DateTime?")]),
        ("GetTopProducts", [("fromDate", "DateTime?"), ("toDate", "DateTime?"), ("top", "int")]),
    ], "Route: /api/admin/reports/* (2 API)")
    return m
