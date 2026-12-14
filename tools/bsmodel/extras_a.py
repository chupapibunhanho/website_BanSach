# -*- coding: utf-8 -*-
"""Extra enums and the account/book/cart DTOs."""

from .core import C_DTO


def dto(m, name, attrs, note=""):
    c = m.add_class(name, "DTOs", "dto", note)
    for n, t in attrs:
        m.add_attr(name, n, t)
    return c


def build(m):
    # ------------------------------------------------------------ 8th enum
    m.add_class("BookSortOrder", "Enums", "enum",
                "Thứ tự sắp xếp danh sách sách (query sort)")
    for lit in ("NEWEST", "PRICE_ASC", "PRICE_DESC", "TITLE_ASC", "BEST_SELLING"):
        m.add_lit("BookSortOrder", lit)

    # ------------------------------------------------------------ auth / profile
    dto(m, "RegisterRequest", [
        ("FullName", "string"), ("Email", "string"),
        ("Password", "string"), ("RePassword", "string")],
        "POST /api/accounts/register")
    dto(m, "LoginRequest", [("Email", "string"), ("Password", "string")],
        "POST /api/auth/login")
    dto(m, "LoginResponse", [
        ("ErrCode", "int"), ("ErrDesc", "string"), ("UserRole", "UserRole"),
        ("UserId", "long"), ("FullName", "string")],
        "Trả ErrCode + UserRole để client điều hướng")
    dto(m, "ChangePasswordRequest", [
        ("OldPassword", "string"), ("NewPassword", "string"), ("RePassword", "string")],
        "PUT /api/me/password")
    dto(m, "ForgotPasswordRequest", [
        ("Email", "string"), ("NewPassword", "string"), ("RePassword", "string")],
        "POST /api/auth/password-reset-requests")
    dto(m, "UpdateProfileRequest", [("FullName", "string"), ("Phone", "string")],
        "PUT /api/me/profile")
    dto(m, "AddressDto", [
        ("AddressId", "long"), ("RecipientName", "string"), ("PhoneNumber", "string?"),
        ("AddressLine1", "string"), ("City", "string"), ("PostalCode", "string?"),
        ("IsDefault", "bool")], "Dữ liệu địa chỉ giao hàng trả về")
    dto(m, "AddressRequest", [
        ("RecipientName", "string"), ("PhoneNumber", "string?"),
        ("AddressLine1", "string"), ("City", "string"), ("PostalCode", "string?")],
        "POST/PUT /api/me/addresses")

    # ------------------------------------------------------------ books
    dto(m, "BookListQuery", [
        ("CategoryId", "int?"), ("PriceRange", "string?"), ("MinRating", "double?"),
        ("BestSeller", "bool?"), ("Q", "string?"), ("Page", "int"), ("PageSize", "int"),
        ("Sort", "BookSortOrder")], "Query string của GET /api/books")
    dto(m, "BookListItemDto", [
        ("BookId", "long"), ("ISBN13", "string"), ("Title", "string"),
        ("Price", "decimal"), ("CoverUrl", "string?"), ("Stock", "int"),
        ("AvgRating", "double"), ("Authors", "List<string>")],
        "Một dòng trong danh sách / gợi ý sách")
    dto(m, "BookDetailDto", [
        ("BookId", "long"), ("ISBN13", "string"), ("Title", "string"),
        ("Price", "decimal"), ("Stock", "int"), ("CoverUrl", "string?"),
        ("Description", "string?"), ("Active", "bool"),
        ("Category", "CategoryDto?"), ("Publisher", "PublisherDto?"),
        ("Authors", "List<AuthorDto>"), ("Reviews", "List<ReviewDto>")],
        "Chi tiết sách kèm category, publisher, authors, reviews")
    dto(m, "CategoryDto", [
        ("CategoryId", "int"), ("CategoryCode", "string"), ("Name", "string")])
    dto(m, "PublisherDto", [("PublisherId", "int"), ("PublisherName", "string")])
    dto(m, "AuthorDto", [("AuthorId", "int"), ("AuthorName", "string")])
    dto(m, "BookSearchSuggestionDto", [
        ("Id", "long"), ("Title", "string"), ("Price", "decimal"),
        ("Author", "string"), ("Cover", "string?")],
        "GET /api/books/search-suggestions")
    dto(m, "ReviewDto", [
        ("ReviewId", "long"), ("BookId", "long"), ("UserId", "long"),
        ("UserName", "string"), ("Rating", "byte"), ("Title", "string?"),
        ("Comment", "string?"), ("CreatedAtUtc", "DateTime")])
    dto(m, "ReviewUpsertRequest", [
        ("Rating", "byte"), ("Title", "string?"), ("Comment", "string?")],
        "PUT /api/books/{bookId}/my-review (rating 1..5)")

    # ------------------------------------------------------------ cart
    dto(m, "CartItemDto", [
        ("BookId", "long"), ("Title", "string"), ("CoverUrl", "string?"),
        ("UnitPrice", "decimal"), ("Quantity", "int"), ("LineTotal", "decimal")])
    dto(m, "CartDto", [
        ("Items", "List<CartItemDto>"), ("CouponCode", "string?"),
        ("Subtotal", "decimal"), ("ShippingFee", "decimal"),
        ("Discount", "decimal"), ("Total", "decimal"), ("Count", "int")],
        "Giỏ hàng lưu trong Session (Dictionary<BookId, Quantity>)")
    dto(m, "AddCartItemRequest", [("BookId", "long"), ("Quantity", "int")],
        "POST /api/cart/items")
    dto(m, "UpdateCartItemRequest", [("Quantity", "int")],
        "PUT /api/cart/items/{bookId} (0 = xóa dòng)")
    dto(m, "ApplyCouponRequest", [("Code", "string")], "POST /api/cart/coupon")
    dto(m, "CartSummaryDto", [
        ("CouponCode", "string?"), ("Subtotal", "decimal"), ("ShippingFee", "decimal"),
        ("Discount", "decimal"), ("Total", "decimal"), ("Count", "int")],
        "Data của FunctResult cho các API cập nhật giỏ")
    return m
