# -*- coding: utf-8 -*-
"""Dependencies between controllers, services, clients and infrastructure."""

CTRL_SERVICES = {
    "AccountController": ["AuthService"],
    "ProfileController": ["UserService", "AuthService"],
    "BookController": ["BookSearchService", "ReviewService"],
    "HomeController": ["BookSearchService"],
    "WishlistController": ["WishlistService"],
    "CartController": ["CartService", "CouponService"],
    "CheckoutController": ["OrderService", "PaymentService", "CartService"],
    "MyOrderController": ["OrderService"],
    "AdminBookController": ["BookService", "FileStorageService"],
    "AdminCategoryController": ["CategoryService"],
    "AdminAuthorController": ["AuthorService"],
    "AdminPublisherController": ["PublisherService"],
    "AdminCustomerController": ["UserService"],
    "AdminCouponController": ["CouponService"],
    "AdminPaymentMethodController": ["PaymentMethodService"],
    "AdminOrderController": ["OrderService", "ShipmentService"],
    "AdminReviewController": ["ReviewService"],
    "DashboardController": ["DashboardService"],
    "ReportController": ["ReportService"],
}

SERVICE_MODELS = {
    "PaymentMethodService": ["PaymentMethod"],
    "DashboardService": ["Book", "User", "Order", "BookReview"],
    "ReportService": ["Order", "OrderItem", "Book"],
    "BookSearchService": ["Book", "Category", "BookReview", "Author"],
    "ShipmentService": ["Order"],
    "FileStorageService": ["Book"],
    "EmailService": ["Order", "Payment"],
    "AiContentService": ["Book", "BookReview"],
    "RecommendationService": ["Book", "OrderItem", "Favorite"],
    "NotificationService": ["Order", "Payment"],
    "SessionService": ["User", "ShoppingCart", "CartItem"],
}

SERVICE_CLIENTS = {
    "AiContentService": ["GeminiClient"],
    "EmailService": ["EmailClient"],
    "FileStorageService": ["FileStorageClient"],
    "ShipmentService": ["EmailClient"],
}

SERVICE_INFRA = {
    "AuthService": ["SessionManager"],
    "CartService": ["SessionService"],
    "OrderService": ["UnitOfWork"],
    "PaymentService": ["UnitOfWork"],
    "CouponService": ["UnitOfWork"],
}

INFRA_DEPS = {
    "BookStoreDbContext": ["User", "Book", "Order", "Coupon", "Payment",
                           "BookReview", "Category", "Author"],
    "GenericRepository<T>": ["BookStoreDbContext"],
    "UnitOfWork": ["BookStoreDbContext", "GenericRepository<T>"],
    "SessionManager": ["User"],
    "ApiResultFactory": ["FunctResult", "ApiResponse<T>"],
}


def build(m):
    existing = set((a, b) for a, b, _ in m.deps)

    def dep(a, b, label=""):
        if a in m.classes and b in m.classes and (a, b) not in existing:
            m.deps.append((a, b, label))
            existing.add((a, b))

    for c, services in CTRL_SERVICES.items():
        for s in services:
            dep(c, s)

    for s, models in SERVICE_MODELS.items():
        for t in models:
            dep(s, t)

    for s, clients in SERVICE_CLIENTS.items():
        for t in clients:
            dep(s, t)

    for s, infra in SERVICE_INFRA.items():
        for t in infra:
            dep(s, t)

    for s, targets in INFRA_DEPS.items():
        for t in targets:
            dep(s, t)
    return m
