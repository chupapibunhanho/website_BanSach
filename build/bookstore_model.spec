PKG|Enums|#DDEBF7|1. Enums - miền giá trị cố định (status/type + error codes)
PKG|Models|#FFF2CC|2. Models / Entities - ánh xạ 1-1 với 18 bảng BookStoreDb.sql
PKG|DTOs|#EDEDED|3. DTOs / ViewModels - request & response contract của 80 API
PKG|Services|#E2EFDA|4. Services (BLL) - CRUD + nghiệp vụ, transaction, workflow
PKG|Controllers|#DDEBF7|5. Controllers (Presentation) - route tương ứng 80 API
PKG|External|#FCE4D6|6. External Clients - thanh toán, email, lưu trữ, Gemini AI
PKG|Infra|#E7E6E6|7. Infrastructure - EF DbContext, Repository, UnitOfWork, Session
CLS|Enums|UserRole|enum|#DDEBF7|
LIT|UserRole|ADMIN
LIT|UserRole|CUSTOMER
CLS|Enums|OrderStatus|enum|#DDEBF7|
LIT|OrderStatus|PENDING
LIT|OrderStatus|CONFIRMED
LIT|OrderStatus|PROCESSING
LIT|OrderStatus|SHIPPING
LIT|OrderStatus|COMPLETED
LIT|OrderStatus|CANCELLED
LIT|OrderStatus|RETURNED
CLS|Enums|OrderPaymentStatus|enum|#DDEBF7|
LIT|OrderPaymentStatus|UNPAID
LIT|OrderPaymentStatus|PENDING
LIT|OrderPaymentStatus|PAID
LIT|OrderPaymentStatus|FAILED
LIT|OrderPaymentStatus|REFUNDED
CLS|Enums|ShipmentStatus|enum|#DDEBF7|
LIT|ShipmentStatus|NOT_REQUIRED
LIT|ShipmentStatus|PENDING
LIT|ShipmentStatus|IN_TRANSIT
LIT|ShipmentStatus|DELIVERED
LIT|ShipmentStatus|FAILED
CLS|Enums|PaymentStatus|enum|#DDEBF7|
LIT|PaymentStatus|PENDING
LIT|PaymentStatus|PAID
LIT|PaymentStatus|FAILED
LIT|PaymentStatus|REFUNDED
CLS|Enums|CouponType|enum|#DDEBF7|
LIT|CouponType|AMOUNT
LIT|CouponType|PERCENT
CLS|Enums|PaymentMethodCode|enum|#DDEBF7|
LIT|PaymentMethodCode|COD
LIT|PaymentMethodCode|VNPAY
LIT|PaymentMethodCode|MOMO
LIT|PaymentMethodCode|BANK_TRANSFER
CLS|Models|Role|entity|#FFF2CC|
ATTR|Role|+|RoleId|int {PK}
ATTR|Role|+|RoleName|UserRole {UQ}
CLS|Models|User|entity|#FFF2CC|
ATTR|User|+|UserId|long {PK}
ATTR|User|+|Email|string {UQ}
ATTR|User|+|Password|string?
ATTR|User|+|FullName|string
ATTR|User|+|RoleId|int {FK}
ATTR|User|+|IsActive|bool
ATTR|User|+|CreatedAtUtc|DateTime
CLS|Models|Address|entity|#FFF2CC|
ATTR|Address|+|AddressId|long {PK}
ATTR|Address|+|UserId|long {FK}
ATTR|Address|+|RecipientName|string
ATTR|Address|+|PhoneNumber|string?
ATTR|Address|+|AddressLine1|string
ATTR|Address|+|City|string
ATTR|Address|+|PostalCode|string?
ATTR|Address|+|IsDefault|bool
ATTR|Address|+|IsDeleted|bool
ATTR|Address|+|CreatedAtUtc|DateTime
ATTR|Address|+|UpdatedAtUtc|DateTime
ATTR|Address|+|DeletedAtUtc|DateTime?
CLS|Models|Category|entity|#FFF2CC|
ATTR|Category|+|CategoryId|int {PK}
ATTR|Category|+|CategoryCode|string {UQ}
ATTR|Category|+|Name|string
ATTR|Category|+|IsDeleted|bool
ATTR|Category|+|UpdatedAtUtc|DateTime
ATTR|Category|+|DeletedAtUtc|DateTime?
CLS|Models|Publisher|entity|#FFF2CC|
ATTR|Publisher|+|PublisherId|int {PK}
ATTR|Publisher|+|PublisherName|string {UQ}
ATTR|Publisher|+|IsDeleted|bool
ATTR|Publisher|+|UpdatedAtUtc|DateTime
ATTR|Publisher|+|DeletedAtUtc|DateTime?
CLS|Models|Author|entity|#FFF2CC|
ATTR|Author|+|AuthorId|int {PK}
ATTR|Author|+|AuthorName|string
ATTR|Author|+|IsDeleted|bool
ATTR|Author|+|UpdatedAtUtc|DateTime
ATTR|Author|+|DeletedAtUtc|DateTime?
CLS|Models|Book|entity|#FFF2CC|
ATTR|Book|+|BookId|long {PK}
ATTR|Book|+|ISBN13|string {UQ}
ATTR|Book|+|Title|string
ATTR|Book|+|CategoryId|int? {FK}
ATTR|Book|+|PublisherId|int? {FK}
ATTR|Book|+|Price|decimal
ATTR|Book|+|Stock|int
ATTR|Book|+|CoverUrl|string?
ATTR|Book|+|Description|string?
ATTR|Book|+|Active|bool
ATTR|Book|+|IsDeleted|bool
ATTR|Book|+|CreatedAtUtc|DateTime
ATTR|Book|+|UpdatedAtUtc|DateTime
ATTR|Book|+|DeletedAtUtc|DateTime?
CLS|Models|BookAuthor|entity|#FFF2CC|
ATTR|BookAuthor|+|BookId|long {PK, FK}
ATTR|BookAuthor|+|AuthorId|int {PK, FK}
CLS|Models|ShoppingCart|entity|#FFF2CC|
ATTR|ShoppingCart|+|CartId|long {PK}
ATTR|ShoppingCart|+|UserId|long {FK, UQ}
ATTR|ShoppingCart|+|CreatedAtUtc|DateTime
CLS|Models|CartItem|entity|#FFF2CC|
ATTR|CartItem|+|CartItemId|long {PK}
ATTR|CartItem|+|CartId|long {FK}
ATTR|CartItem|+|BookId|long {FK}
ATTR|CartItem|+|Quantity|int
CLS|Models|Favorite|entity|#FFF2CC|
ATTR|Favorite|+|UserId|long {PK, FK}
ATTR|Favorite|+|BookId|long {PK, FK}
ATTR|Favorite|+|CreatedAtUtc|DateTime
CLS|Models|PaymentMethod|entity|#FFF2CC|
ATTR|PaymentMethod|+|MethodId|int {PK}
ATTR|PaymentMethod|+|MethodCode|PaymentMethodCode {UQ}
ATTR|PaymentMethod|+|MethodName|string
CLS|Models|Order|entity|#FFF2CC|
ATTR|Order|+|OrderId|long {PK}
ATTR|Order|+|OrderCode|string {UQ}
ATTR|Order|+|UserId|long? {FK}
ATTR|Order|+|BuyerName|string
ATTR|Order|+|BuyerEmail|string
ATTR|Order|+|BuyerPhone|string?
ATTR|Order|+|ShipAddress|string
ATTR|Order|+|StatusCode|OrderStatus
ATTR|Order|+|PaymentStatusCode|OrderPaymentStatus
ATTR|Order|+|PaymentMethodId|int? {FK}
ATTR|Order|+|Subtotal|decimal
ATTR|Order|+|DiscountTotal|decimal
ATTR|Order|+|ShippingFee|decimal
ATTR|Order|+|GrandTotal|decimal {computed}
ATTR|Order|+|CarrierName|string?
ATTR|Order|+|TrackingNumber|string? {UQ}
ATTR|Order|+|ShipmentStatusCode|ShipmentStatus?
ATTR|Order|+|ShippedAtUtc|DateTime?
ATTR|Order|+|DeliveredAtUtc|DateTime?
ATTR|Order|+|CreatedAtUtc|DateTime
ATTR|Order|+|CompletedAtUtc|DateTime?
CLS|Models|OrderItem|entity|#FFF2CC|
ATTR|OrderItem|+|OrderItemId|long {PK}
ATTR|OrderItem|+|OrderId|long {FK}
ATTR|OrderItem|+|BookId|long {FK}
ATTR|OrderItem|+|Quantity|int
ATTR|OrderItem|+|UnitPrice|decimal
CLS|Models|Payment|entity|#FFF2CC|
ATTR|Payment|+|PaymentId|long {PK}
ATTR|Payment|+|OrderId|long {FK}
ATTR|Payment|+|PaymentMethodId|int? {FK}
ATTR|Payment|+|PaymentCode|string {UQ}
ATTR|Payment|+|Amount|decimal
ATTR|Payment|+|Currency|string
ATTR|Payment|+|StatusCode|PaymentStatus
ATTR|Payment|+|PaidAtUtc|DateTime?
ATTR|Payment|+|CreatedAtUtc|DateTime
CLS|Models|Coupon|entity|#FFF2CC|
ATTR|Coupon|+|CouponId|long {PK}
ATTR|Coupon|+|Code|string {UQ}
ATTR|Coupon|+|Type|CouponType
ATTR|Coupon|+|Value|decimal
ATTR|Coupon|+|IsActive|bool
ATTR|Coupon|+|MaxUses|int?
ATTR|Coupon|+|UsedCount|int
ATTR|Coupon|+|RemainingCount|int? {computed}
ATTR|Coupon|+|CreatedAtUtc|DateTime
CLS|Models|CouponRedemption|entity|#FFF2CC|
ATTR|CouponRedemption|+|RedemptionId|long {PK}
ATTR|CouponRedemption|+|CouponId|long {FK}
ATTR|CouponRedemption|+|OrderId|long {FK, UQ}
ATTR|CouponRedemption|+|UserId|long {FK}
ATTR|CouponRedemption|+|AmountApplied|decimal
ATTR|CouponRedemption|+|RedeemedAtUtc|DateTime
CLS|Models|BookReview|entity|#FFF2CC|
ATTR|BookReview|+|ReviewId|long {PK}
ATTR|BookReview|+|BookId|long {FK}
ATTR|BookReview|+|UserId|long {FK}
ATTR|BookReview|+|Rating|byte
ATTR|BookReview|+|Title|string?
ATTR|BookReview|+|Comment|string?
ATTR|BookReview|+|IsDeleted|bool
ATTR|BookReview|+|CreatedAtUtc|DateTime
ATTR|BookReview|+|UpdatedAtUtc|DateTime
ATTR|BookReview|+|DeletedAtUtc|DateTime?
CLS|Services|AuthService|service|#E2EFDA|
OP|AuthService|+|register|User|email:string;password:string;fullName:string
OP|AuthService|+|login|User|email:string;password:string
OP|AuthService|+|logout|void|
OP|AuthService|+|changePassword|bool|userId:long;oldPwd:string;newPwd:string
OP|AuthService|+|forgotPassword|bool|email:string
OP|AuthService|+|resetPassword|bool|token:string;newPwd:string
OP|AuthService|+|getCurrentUser|User|
CLS|Services|UserService|service|#E2EFDA|
OP|UserService|+|getAll|List<User>|
OP|UserService|+|getById|User|id:long
OP|UserService|+|create|User|user:User
OP|UserService|+|update|bool|user:User
OP|UserService|+|delete|bool|id:long
OP|UserService|+|setActive|bool|id:long;isActive:bool
OP|UserService|+|getAddresses|List<Address>|userId:long
OP|UserService|+|addAddress|Address|address:Address
OP|UserService|+|updateAddress|bool|address:Address
OP|UserService|+|deleteAddress|bool|id:long
OP|UserService|+|setDefaultAddress|bool|userId:long;addressId:long
OP|UserService|+|updateProfile|bool|userId:long;fullName:string;phone:string
OP|UserService|+|getByEmail|User|email:string
CLS|Services|CategoryService|service|#E2EFDA|
OP|CategoryService|+|getAll|List<Category>|
OP|CategoryService|+|getById|Category|id:int
OP|CategoryService|+|create|Category|category:Category
OP|CategoryService|+|update|bool|category:Category
OP|CategoryService|+|delete|bool|id:int
CLS|Services|PublisherService|service|#E2EFDA|
OP|PublisherService|+|getAll|List<Publisher>|
OP|PublisherService|+|getById|Publisher|id:int
OP|PublisherService|+|create|Publisher|publisher:Publisher
OP|PublisherService|+|update|bool|publisher:Publisher
OP|PublisherService|+|delete|bool|id:int
CLS|Services|AuthorService|service|#E2EFDA|
OP|AuthorService|+|getAll|List<Author>|
OP|AuthorService|+|getById|Author|id:int
OP|AuthorService|+|create|Author|author:Author
OP|AuthorService|+|update|bool|author:Author
OP|AuthorService|+|delete|bool|id:int
CLS|Services|BookService|service|#E2EFDA|
OP|BookService|+|getAll|List<Book>|
OP|BookService|+|getById|Book|id:long
OP|BookService|+|create|Book|book:Book
OP|BookService|+|update|bool|book:Book
OP|BookService|+|delete|bool|id:long
OP|BookService|+|search|List<Book>|keyword:string;categoryId:int?;publisherId:int?
OP|BookService|+|setActive|bool|id:long;active:bool
OP|BookService|+|updateStock|bool|id:long;quantity:int
OP|BookService|+|getAuthors|List<Author>|bookId:long
OP|BookService|+|addAuthor|bool|bookId:long;authorId:int
OP|BookService|+|removeAuthor|bool|bookId:long;authorId:int
OP|BookService|+|uploadCover|string|bookId:long;file:Stream
OP|BookService|+|getLookups|LookupBundleDto|
CLS|Services|CartService|service|#E2EFDA|
OP|CartService|+|getCart|ShoppingCart|userId:long
OP|CartService|+|addItem|CartItem|userId:long;bookId:long;quantity:int
OP|CartService|+|updateQuantity|bool|cartItemId:long;quantity:int
OP|CartService|+|removeItem|bool|cartItemId:long
OP|CartService|+|clearCart|bool|userId:long
CLS|Services|OrderService|service|#E2EFDA|
OP|OrderService|+|getAll|List<Order>|
OP|OrderService|+|getById|Order|id:long
OP|OrderService|+|getByUser|List<Order>|userId:long
OP|OrderService|+|checkout|Order|userId:long?;addressId:long?;methodId:int?;couponCode:string
OP|OrderService|+|updateStatus|bool|id:long;status:OrderStatus
OP|OrderService|+|cancel|bool|id:long;reason:string
OP|OrderService|+|updateShipment|bool|id:long;carrier:string;tracking:string;status:ShipmentStatus
OP|OrderService|+|delete|bool|id:long
OP|OrderService|+|getMyOrders|List<OrderDto>|userId:long
OP|OrderService|+|getMyOrder|OrderDetailDto|userId:long;orderId:long
OP|OrderService|+|requestCancellation|bool|userId:long;orderId:long
CLS|Services|PaymentService|service|#E2EFDA|
OP|PaymentService|+|getMethods|List<PaymentMethod>|
OP|PaymentService|+|getById|Payment|id:long
OP|PaymentService|+|getByOrder|List<Payment>|orderId:long
OP|PaymentService|+|create|Payment|orderId:long;methodId:int?
OP|PaymentService|+|processPayment|string|paymentId:long
OP|PaymentService|+|handleCallback|bool|payload:string
OP|PaymentService|+|refund|bool|paymentId:long
OP|PaymentService|+|updateStatus|bool|id:long;status:PaymentStatus
CLS|Services|CouponService|service|#E2EFDA|
OP|CouponService|+|getAll|List<Coupon>|
OP|CouponService|+|getById|Coupon|id:long
OP|CouponService|+|create|Coupon|coupon:Coupon
OP|CouponService|+|update|bool|coupon:Coupon
OP|CouponService|+|delete|bool|id:long
OP|CouponService|+|validate|Coupon|code:string;userId:long;subtotal:decimal
OP|CouponService|+|apply|CouponRedemption|code:string;orderId:long;userId:long
OP|CouponService|+|getRedemptions|List<CouponRedemption>|couponId:long
CLS|Services|ReviewService|service|#E2EFDA|
OP|ReviewService|+|getByBook|List<BookReview>|bookId:long
OP|ReviewService|+|getById|BookReview|id:long
OP|ReviewService|+|create|BookReview|review:BookReview
OP|ReviewService|+|update|bool|review:BookReview
OP|ReviewService|+|delete|bool|id:long
OP|ReviewService|+|getAverageRating|double|bookId:long
OP|ReviewService|+|getMyReview|ReviewDto|bookId:long;userId:long
OP|ReviewService|+|upsertMyReview|bool|bookId:long;userId:long;request:ReviewUpsertRequest
OP|ReviewService|+|getRecent|List<ReviewDto>|days:int
CLS|External|VnPayClient|client|#FCE4D6|
OP|VnPayClient|+|createPaymentUrl|string|orderId:long;amount:decimal
OP|VnPayClient|+|verifyReturn|bool|query:string
OP|VnPayClient|+|queryTransaction|string|txnRef:string
OP|VnPayClient|+|refund|bool|txnRef:string;amount:decimal
CLS|External|MoMoClient|client|#FCE4D6|
OP|MoMoClient|+|createPayment|string|orderId:long;amount:decimal
OP|MoMoClient|+|verifyCallback|bool|payload:string
OP|MoMoClient|+|queryTransaction|string|orderId:string
OP|MoMoClient|+|refund|bool|orderId:string;amount:decimal
CLS|External|EmailClient|client|#FCE4D6|
OP|EmailClient|+|sendOrderConfirmation|void|order:Order
OP|EmailClient|+|sendPaymentReceipt|void|payment:Payment
OP|EmailClient|+|sendPasswordReset|void|email:string;token:string
OP|EmailClient|+|sendShippingUpdate|void|order:Order
CLS|External|FileStorageClient|client|#FCE4D6|
OP|FileStorageClient|+|uploadImage|string|file:Stream
OP|FileStorageClient|+|deleteImage|bool|url:string
OP|FileStorageClient|+|getImageUrl|string|key:string
CLS|Services|WishlistService|service|#E2EFDA|
OP|WishlistService|+|getByUser|List<Favorite>|userId:long
OP|WishlistService|+|add|bool|userId:long;bookId:long
OP|WishlistService|+|remove|bool|userId:long;bookId:long
OP|WishlistService|+|isFavorite|bool|userId:long;bookId:long
CLS|Enums|BookSortOrder|enum|#DDEBF7|Thứ tự sắp xếp danh sách sách (query sort)
LIT|BookSortOrder|NEWEST
LIT|BookSortOrder|PRICE_ASC
LIT|BookSortOrder|PRICE_DESC
LIT|BookSortOrder|TITLE_ASC
LIT|BookSortOrder|BEST_SELLING
CLS|DTOs|RegisterRequest|dto|#EDEDED|POST /api/accounts/register
ATTR|RegisterRequest|+|FullName|string
ATTR|RegisterRequest|+|Email|string
ATTR|RegisterRequest|+|Password|string
ATTR|RegisterRequest|+|RePassword|string
CLS|DTOs|LoginRequest|dto|#EDEDED|POST /api/auth/login
ATTR|LoginRequest|+|Email|string
ATTR|LoginRequest|+|Password|string
CLS|DTOs|LoginResponse|dto|#EDEDED|Trả ErrCode + UserRole để client điều hướng
ATTR|LoginResponse|+|ErrCode|int
ATTR|LoginResponse|+|ErrDesc|string
ATTR|LoginResponse|+|UserRole|UserRole
ATTR|LoginResponse|+|UserId|long
ATTR|LoginResponse|+|FullName|string
CLS|DTOs|ChangePasswordRequest|dto|#EDEDED|PUT /api/me/password
ATTR|ChangePasswordRequest|+|OldPassword|string
ATTR|ChangePasswordRequest|+|NewPassword|string
ATTR|ChangePasswordRequest|+|RePassword|string
CLS|DTOs|ForgotPasswordRequest|dto|#EDEDED|POST /api/auth/password-reset-requests
ATTR|ForgotPasswordRequest|+|Email|string
ATTR|ForgotPasswordRequest|+|NewPassword|string
ATTR|ForgotPasswordRequest|+|RePassword|string
CLS|DTOs|UpdateProfileRequest|dto|#EDEDED|PUT /api/me/profile
ATTR|UpdateProfileRequest|+|FullName|string
ATTR|UpdateProfileRequest|+|Phone|string
CLS|DTOs|AddressDto|dto|#EDEDED|Dữ liệu địa chỉ giao hàng trả về
ATTR|AddressDto|+|AddressId|long
ATTR|AddressDto|+|RecipientName|string
ATTR|AddressDto|+|PhoneNumber|string?
ATTR|AddressDto|+|AddressLine1|string
ATTR|AddressDto|+|City|string
ATTR|AddressDto|+|PostalCode|string?
ATTR|AddressDto|+|IsDefault|bool
CLS|DTOs|AddressRequest|dto|#EDEDED|POST/PUT /api/me/addresses
ATTR|AddressRequest|+|RecipientName|string
ATTR|AddressRequest|+|PhoneNumber|string?
ATTR|AddressRequest|+|AddressLine1|string
ATTR|AddressRequest|+|City|string
ATTR|AddressRequest|+|PostalCode|string?
CLS|DTOs|BookListQuery|dto|#EDEDED|Query string của GET /api/books
ATTR|BookListQuery|+|CategoryId|int?
ATTR|BookListQuery|+|PriceRange|string?
ATTR|BookListQuery|+|MinRating|double?
ATTR|BookListQuery|+|BestSeller|bool?
ATTR|BookListQuery|+|Q|string?
ATTR|BookListQuery|+|Page|int
ATTR|BookListQuery|+|PageSize|int
ATTR|BookListQuery|+|Sort|BookSortOrder
CLS|DTOs|BookListItemDto|dto|#EDEDED|Một dòng trong danh sách / gợi ý sách
ATTR|BookListItemDto|+|BookId|long
ATTR|BookListItemDto|+|ISBN13|string
ATTR|BookListItemDto|+|Title|string
ATTR|BookListItemDto|+|Price|decimal
ATTR|BookListItemDto|+|CoverUrl|string?
ATTR|BookListItemDto|+|Stock|int
ATTR|BookListItemDto|+|AvgRating|double
ATTR|BookListItemDto|+|Authors|List<string>
CLS|DTOs|BookDetailDto|dto|#EDEDED|Chi tiết sách kèm category, publisher, authors, reviews
ATTR|BookDetailDto|+|BookId|long
ATTR|BookDetailDto|+|ISBN13|string
ATTR|BookDetailDto|+|Title|string
ATTR|BookDetailDto|+|Price|decimal
ATTR|BookDetailDto|+|Stock|int
ATTR|BookDetailDto|+|CoverUrl|string?
ATTR|BookDetailDto|+|Description|string?
ATTR|BookDetailDto|+|Active|bool
ATTR|BookDetailDto|+|Category|CategoryDto?
ATTR|BookDetailDto|+|Publisher|PublisherDto?
ATTR|BookDetailDto|+|Authors|List<AuthorDto>
ATTR|BookDetailDto|+|Reviews|List<ReviewDto>
CLS|DTOs|CategoryDto|dto|#EDEDED|
ATTR|CategoryDto|+|CategoryId|int
ATTR|CategoryDto|+|CategoryCode|string
ATTR|CategoryDto|+|Name|string
CLS|DTOs|PublisherDto|dto|#EDEDED|
ATTR|PublisherDto|+|PublisherId|int
ATTR|PublisherDto|+|PublisherName|string
CLS|DTOs|AuthorDto|dto|#EDEDED|
ATTR|AuthorDto|+|AuthorId|int
ATTR|AuthorDto|+|AuthorName|string
CLS|DTOs|BookSearchSuggestionDto|dto|#EDEDED|GET /api/books/search-suggestions
ATTR|BookSearchSuggestionDto|+|Id|long
ATTR|BookSearchSuggestionDto|+|Title|string
ATTR|BookSearchSuggestionDto|+|Price|decimal
ATTR|BookSearchSuggestionDto|+|Author|string
ATTR|BookSearchSuggestionDto|+|Cover|string?
CLS|DTOs|ReviewDto|dto|#EDEDED|
ATTR|ReviewDto|+|ReviewId|long
ATTR|ReviewDto|+|BookId|long
ATTR|ReviewDto|+|UserId|long
ATTR|ReviewDto|+|UserName|string
ATTR|ReviewDto|+|Rating|byte
ATTR|ReviewDto|+|Title|string?
ATTR|ReviewDto|+|Comment|string?
ATTR|ReviewDto|+|CreatedAtUtc|DateTime
CLS|DTOs|ReviewUpsertRequest|dto|#EDEDED|PUT /api/books/{bookId}/my-review (rating 1..5)
ATTR|ReviewUpsertRequest|+|Rating|byte
ATTR|ReviewUpsertRequest|+|Title|string?
ATTR|ReviewUpsertRequest|+|Comment|string?
CLS|DTOs|CartItemDto|dto|#EDEDED|
ATTR|CartItemDto|+|BookId|long
ATTR|CartItemDto|+|Title|string
ATTR|CartItemDto|+|CoverUrl|string?
ATTR|CartItemDto|+|UnitPrice|decimal
ATTR|CartItemDto|+|Quantity|int
ATTR|CartItemDto|+|LineTotal|decimal
CLS|DTOs|CartDto|dto|#EDEDED|Giỏ hàng lưu trong Session (Dictionary<BookId, Quantity>)
ATTR|CartDto|+|Items|List<CartItemDto>
ATTR|CartDto|+|CouponCode|string?
ATTR|CartDto|+|Subtotal|decimal
ATTR|CartDto|+|ShippingFee|decimal
ATTR|CartDto|+|Discount|decimal
ATTR|CartDto|+|Total|decimal
ATTR|CartDto|+|Count|int
CLS|DTOs|AddCartItemRequest|dto|#EDEDED|POST /api/cart/items
ATTR|AddCartItemRequest|+|BookId|long
ATTR|AddCartItemRequest|+|Quantity|int
CLS|DTOs|UpdateCartItemRequest|dto|#EDEDED|PUT /api/cart/items/{bookId} (0 = xóa dòng)
ATTR|UpdateCartItemRequest|+|Quantity|int
CLS|DTOs|ApplyCouponRequest|dto|#EDEDED|POST /api/cart/coupon
ATTR|ApplyCouponRequest|+|Code|string
CLS|DTOs|CartSummaryDto|dto|#EDEDED|Data của FunctResult cho các API cập nhật giỏ
ATTR|CartSummaryDto|+|CouponCode|string?
ATTR|CartSummaryDto|+|Subtotal|decimal
ATTR|CartSummaryDto|+|ShippingFee|decimal
ATTR|CartSummaryDto|+|Discount|decimal
ATTR|CartSummaryDto|+|Total|decimal
ATTR|CartSummaryDto|+|Count|int
CLS|DTOs|CheckoutRequest|dto|#EDEDED|POST /api/orders - shipping_fee & discount_total do server tự tính
ATTR|CheckoutRequest|+|Name|string
ATTR|CheckoutRequest|+|Email|string
ATTR|CheckoutRequest|+|Phone|string
ATTR|CheckoutRequest|+|Address|string
ATTR|CheckoutRequest|+|PaymentMethodCode|string
ATTR|CheckoutRequest|+|CouponCode|string?
ATTR|CheckoutRequest|+|Note|string?
CLS|DTOs|OrderDto|dto|#EDEDED|Dòng danh sách đơn hàng
ATTR|OrderDto|+|OrderId|long
ATTR|OrderDto|+|OrderCode|string
ATTR|OrderDto|+|BuyerName|string
ATTR|OrderDto|+|BuyerEmail|string
ATTR|OrderDto|+|BuyerPhone|string?
ATTR|OrderDto|+|ShipAddress|string
ATTR|OrderDto|+|StatusCode|OrderStatus
ATTR|OrderDto|+|PaymentStatusCode|OrderPaymentStatus
ATTR|OrderDto|+|Subtotal|decimal
ATTR|OrderDto|+|DiscountTotal|decimal
ATTR|OrderDto|+|ShippingFee|decimal
ATTR|OrderDto|+|GrandTotal|decimal
ATTR|OrderDto|+|CarrierName|string?
ATTR|OrderDto|+|TrackingNumber|string?
ATTR|OrderDto|+|CreatedAtUtc|DateTime
CLS|DTOs|OrderItemDto|dto|#EDEDED|
ATTR|OrderItemDto|+|OrderItemId|long
ATTR|OrderItemDto|+|BookId|long
ATTR|OrderItemDto|+|Title|string
ATTR|OrderItemDto|+|CoverUrl|string?
ATTR|OrderItemDto|+|ISBN13|string
ATTR|OrderItemDto|+|Quantity|int
ATTR|OrderItemDto|+|UnitPrice|decimal
ATTR|OrderItemDto|+|LineTotal|decimal
CLS|DTOs|OrderDetailDto|dto|#EDEDED|Chi tiết đơn hàng của tôi / admin
ATTR|OrderDetailDto|+|Order|OrderDto
ATTR|OrderDetailDto|+|PaymentMethodName|string
ATTR|OrderDetailDto|+|ShipmentStatusCode|ShipmentStatus?
ATTR|OrderDetailDto|+|ShippedAtUtc|DateTime?
ATTR|OrderDetailDto|+|DeliveredAtUtc|DateTime?
ATTR|OrderDetailDto|+|CompletedAtUtc|DateTime?
ATTR|OrderDetailDto|+|Items|List<OrderItemDto>
CLS|DTOs|OrderStatusUpdateRequest|dto|#EDEDED|PATCH /api/admin/orders/{orderId}/status
ATTR|OrderStatusUpdateRequest|+|StatusCode|OrderStatus
CLS|DTOs|CancelOrderRequest|dto|#EDEDED|POST .../cancellation
ATTR|CancelOrderRequest|+|Reason|string?
CLS|DTOs|PagedResult<T>|dto|#EDEDED|Wrapper phân trang dùng chung cho các API admin
ATTR|PagedResult<T>|+|Data|List<T>
ATTR|PagedResult<T>|+|CurrentPage|int
ATTR|PagedResult<T>|+|TotalPages|int
ATTR|PagedResult<T>|+|TotalRecords|int
CLS|DTOs|ApiResponse<T>|dto|#EDEDED|Hợp đồng JSON chuẩn {ErrCode, ErrDesc, Data}
ATTR|ApiResponse<T>|+|ErrCode|int
ATTR|ApiResponse<T>|+|ErrDesc|string
ATTR|ApiResponse<T>|+|Data|T
CLS|DTOs|FunctResult|dto|#EDEDED|ErrCode: 0 Empty / 1 Success / 2 Fail / 3 NotExist / 4 Existent / 5 NotLogin
ATTR|FunctResult|+|ErrCode|int
ATTR|FunctResult|+|ErrDesc|string
ATTR|FunctResult|+|Data|object
CLS|DTOs|DashboardSummaryDto|dto|#EDEDED|Doanh thu chỉ cộng đơn PaymentStatusCode = PAID
ATTR|DashboardSummaryDto|+|TotalBooks|int
ATTR|DashboardSummaryDto|+|TotalUsers|int
ATTR|DashboardSummaryDto|+|TotalOrders|int
ATTR|DashboardSummaryDto|+|TotalRevenue|decimal
CLS|DTOs|OrdersByStatusDto|dto|#EDEDED|
ATTR|OrdersByStatusDto|+|StatusCode|OrderStatus
ATTR|OrdersByStatusDto|+|Count|int
CLS|DTOs|TopSellingBookDto|dto|#EDEDED|
ATTR|TopSellingBookDto|+|BookId|long
ATTR|TopSellingBookDto|+|BookTitle|string
ATTR|TopSellingBookDto|+|BookCoverUrl|string?
ATTR|TopSellingBookDto|+|TotalSold|int
ATTR|TopSellingBookDto|+|TotalRevenue|decimal
CLS|DTOs|LowStockBookDto|dto|#EDEDED|Tồn kho < 5 và IsDeleted = false
ATTR|LowStockBookDto|+|BookId|long
ATTR|LowStockBookDto|+|Title|string
ATTR|LowStockBookDto|+|Stock|int
ATTR|LowStockBookDto|+|CategoryName|string
CLS|DTOs|RecentReviewDto|dto|#EDEDED|
ATTR|RecentReviewDto|+|BookTitle|string
ATTR|RecentReviewDto|+|UserName|string
ATTR|RecentReviewDto|+|Rating|byte
ATTR|RecentReviewDto|+|CreatedAtUtc|DateTime
CLS|DTOs|RevenueReportDto|dto|#EDEDED|Chỉ tính đơn COMPLETED, lọc theo CompletedAtUtc
ATTR|RevenueReportDto|+|TotalRevenue|decimal
ATTR|RevenueReportDto|+|TotalOrders|int
ATTR|RevenueReportDto|+|TotalProductsSold|int
ATTR|RevenueReportDto|+|AverageOrderValue|decimal
ATTR|RevenueReportDto|+|ChartData|RevenueChartDto
CLS|DTOs|RevenueChartDto|dto|#EDEDED|
ATTR|RevenueChartDto|+|Labels|List<string>
ATTR|RevenueChartDto|+|Values|List<decimal>
CLS|DTOs|TopProductDto|dto|#EDEDED|
ATTR|TopProductDto|+|BookId|long
ATTR|TopProductDto|+|Title|string
ATTR|TopProductDto|+|TotalQuantity|int
ATTR|TopProductDto|+|TotalRevenue|decimal
CLS|DTOs|BookUpsertRequest|dto|#EDEDED|POST/PUT /api/admin/books - gắn tác giả có sẵn hoặc tạo mới
ATTR|BookUpsertRequest|+|BookId|long?
ATTR|BookUpsertRequest|+|ISBN13|string
ATTR|BookUpsertRequest|+|Title|string
ATTR|BookUpsertRequest|+|Price|decimal
ATTR|BookUpsertRequest|+|CategoryId|int?
ATTR|BookUpsertRequest|+|PublisherId|int?
ATTR|BookUpsertRequest|+|Stock|int
ATTR|BookUpsertRequest|+|CoverUrl|string?
ATTR|BookUpsertRequest|+|Description|string?
ATTR|BookUpsertRequest|+|Active|bool
ATTR|BookUpsertRequest|+|AuthorIds|List<int>
ATTR|BookUpsertRequest|+|NewAuthors|List<string>
CLS|DTOs|CouponDto|dto|#EDEDED|
ATTR|CouponDto|+|CouponId|long
ATTR|CouponDto|+|Code|string
ATTR|CouponDto|+|Type|CouponType
ATTR|CouponDto|+|Value|decimal
ATTR|CouponDto|+|IsActive|bool
ATTR|CouponDto|+|MaxUses|int?
ATTR|CouponDto|+|UsedCount|int
ATTR|CouponDto|+|RemainingCount|int?
ATTR|CouponDto|+|CreatedAtUtc|DateTime
CLS|DTOs|CouponUpsertRequest|dto|#EDEDED|MaxUses không nhỏ hơn UsedCount
ATTR|CouponUpsertRequest|+|CouponId|long?
ATTR|CouponUpsertRequest|+|Code|string
ATTR|CouponUpsertRequest|+|Type|CouponType
ATTR|CouponUpsertRequest|+|Value|decimal
ATTR|CouponUpsertRequest|+|IsActive|bool
ATTR|CouponUpsertRequest|+|MaxUses|int?
CLS|DTOs|PaymentMethodDto|dto|#EDEDED|
ATTR|PaymentMethodDto|+|MethodId|int
ATTR|PaymentMethodDto|+|MethodCode|PaymentMethodCode
ATTR|PaymentMethodDto|+|MethodName|string
CLS|DTOs|CustomerDto|dto|#EDEDED|
ATTR|CustomerDto|+|UserId|long
ATTR|CustomerDto|+|Email|string
ATTR|CustomerDto|+|FullName|string
ATTR|CustomerDto|+|RoleId|int
ATTR|CustomerDto|+|IsActive|bool
ATTR|CustomerDto|+|CreatedAtUtc|DateTime
CLS|DTOs|CustomerUpsertRequest|dto|#EDEDED|
ATTR|CustomerUpsertRequest|+|UserId|long?
ATTR|CustomerUpsertRequest|+|Email|string
ATTR|CustomerUpsertRequest|+|Password|string?
ATTR|CustomerUpsertRequest|+|FullName|string
ATTR|CustomerUpsertRequest|+|IsActive|bool
CLS|DTOs|LookupDto|dto|#EDEDED|Cặp Id/Name cho dropdown
ATTR|LookupDto|+|Id|int
ATTR|LookupDto|+|Name|string
CLS|DTOs|LookupBundleDto|dto|#EDEDED|GET /api/admin/books/lookups
ATTR|LookupBundleDto|+|Categories|List<LookupDto>
ATTR|LookupBundleDto|+|Publishers|List<LookupDto>
ATTR|LookupBundleDto|+|Authors|List<LookupDto>
CLS|Services|PaymentMethodService|service|#E2EFDA|CRUD phương thức thanh toán cho admin
OP|PaymentMethodService|+|getAll|List<PaymentMethod>|
OP|PaymentMethodService|+|getById|PaymentMethod|id:int
OP|PaymentMethodService|+|create|PaymentMethod|method:PaymentMethod
OP|PaymentMethodService|+|update|bool|method:PaymentMethod
OP|PaymentMethodService|+|delete|bool|id:int
CLS|Services|DashboardService|service|#E2EFDA|Tổng hợp số liệu dashboard (doanh thu chỉ tính PAID)
OP|DashboardService|+|getSummary|DashboardSummaryDto|days:int
OP|DashboardService|+|getOrdersByStatus|List<OrdersByStatusDto>|days:int
OP|DashboardService|+|getTopSellingBooks|List<TopSellingBookDto>|days:int;top:int
OP|DashboardService|+|getLowStockBooks|List<LowStockBookDto>|threshold:int
OP|DashboardService|+|getRecentReviews|List<RecentReviewDto>|days:int
CLS|Services|ReportService|service|#E2EFDA|Báo cáo doanh thu chỉ tính đơn COMPLETED theo CompletedAtUtc
OP|ReportService|+|getRevenue|RevenueReportDto|fromDate:DateTime?;toDate:DateTime?
OP|ReportService|+|getTopProducts|List<TopProductDto>|fromDate:DateTime?;toDate:DateTime?;top:int
CLS|Services|BookSearchService|service|#E2EFDA|Tìm kiếm, lọc, gợi ý, best-seller, sách mới cho trang khách
OP|BookSearchService|+|search|PagedResult<BookListItemDto>|query:BookListQuery
OP|BookSearchService|+|getSuggestions|List<BookSearchSuggestionDto>|q:string;take:int
OP|BookSearchService|+|getBestSellers|List<BookListItemDto>|count:int
OP|BookSearchService|+|getNewest|List<BookListItemDto>|count:int
OP|BookSearchService|+|getCategories|List<CategoryDto>|count:int
OP|BookSearchService|+|getRelatedBooks|List<BookListItemDto>|bookId:long;count:int
CLS|Services|ShipmentService|service|#E2EFDA|Cập nhật carrier/tracking và trạng thái giao hàng
OP|ShipmentService|+|updateShipment|bool|orderId:long;carrier:string;tracking:string;status:ShipmentStatus
OP|ShipmentService|+|getTracking|OrderDetailDto|orderId:long
OP|ShipmentService|+|markDelivered|bool|orderId:long
CLS|Services|FileStorageService|service|#E2EFDA|Lưu ảnh bìa vào ~/Content/covers
OP|FileStorageService|+|uploadCover|string|file:Stream
OP|FileStorageService|+|deleteImage|bool|url:string
OP|FileStorageService|+|validateImage|bool|fileName:string
CLS|Services|EmailService|service|#E2EFDA|Gửi email giao dịch (xác nhận đơn, biên lai, cấp lại mật khẩu)
OP|EmailService|+|sendOrderConfirmation|void|order:Order
OP|EmailService|+|sendPaymentReceipt|void|payment:Payment
OP|EmailService|+|sendPasswordReset|void|email:string;newPassword:string
OP|EmailService|+|sendShippingUpdate|void|order:Order
CLS|Services|AiContentService|service|#E2EFDA|AI: sinh mô tả sách, tóm tắt đánh giá, trợ lý hỏi đáp - gọi GeminiClient
OP|AiContentService|+|generateDescription|string|title:string;authorNames:string;categoryName:string
OP|AiContentService|+|summarizeReviews|string|bookId:long
OP|AiContentService|+|chat|string|question:string;context:string
CLS|Services|RecommendationService|service|#E2EFDA|Gợi ý sách theo category/tác giả/lịch sử mua
OP|RecommendationService|+|getRelatedBooks|List<BookListItemDto>|bookId:long;count:int
OP|RecommendationService|+|getForUser|List<BookListItemDto>|userId:long;count:int
CLS|Services|NotificationService|service|#E2EFDA|Thông báo trong ứng dụng / đẩy sang EmailService
OP|NotificationService|+|notifyOrderStatus|void|order:Order
OP|NotificationService|+|notifyPayment|void|payment:Payment
CLS|Services|SessionService|service|#E2EFDA|Quản lý Session: login_acc, user_id, user_email, user_fullname, user_role
OP|SessionService|+|setLogin|void|user:User
OP|SessionService|+|clear|void|
OP|SessionService|+|getUserId|long?|
OP|SessionService|+|getRole|UserRole|
OP|SessionService|+|getCart|Dictionary<long,int>|
OP|SessionService|+|saveCart|void|cart:Dictionary<long,int>
CLS|Controllers|AccountController|controller|#DDEBF7|Route: /api/accounts/*, /api/auth/* (4 API)
OP|AccountController|+|Register|IActionResult|request:RegisterRequest
OP|AccountController|+|Login|IActionResult|request:LoginRequest
OP|AccountController|+|Logout|IActionResult|
OP|AccountController|+|RequestPasswordReset|IActionResult|request:ForgotPasswordRequest
CLS|Controllers|ProfileController|controller|#DDEBF7|Route: /api/me/* (6 API: password, profile, addresses)
OP|ProfileController|+|ChangePassword|IActionResult|request:ChangePasswordRequest
OP|ProfileController|+|UpdateProfile|IActionResult|request:UpdateProfileRequest
OP|ProfileController|+|GetAddresses|IActionResult|
OP|ProfileController|+|AddAddress|IActionResult|request:AddressRequest
OP|ProfileController|+|UpdateAddress|IActionResult|addressId:long;request:AddressRequest
OP|ProfileController|+|DeleteAddress|IActionResult|addressId:long
OP|ProfileController|+|SetDefaultAddress|IActionResult|addressId:long
CLS|Controllers|BookController|controller|#DDEBF7|Route: /api/books/* - danh sách, autocomplete, review của tôi
OP|BookController|+|GetBooks|IActionResult|query:BookListQuery
OP|BookController|+|GetSearchSuggestions|IActionResult|q:string;take:int
OP|BookController|+|GetMyReview|IActionResult|bookId:long
OP|BookController|+|UpsertMyReview|IActionResult|bookId:long;request:ReviewUpsertRequest
CLS|Controllers|HomeController|controller|#DDEBF7|Route: /api/home/* - partial view cho trang chủ
OP|HomeController|+|GetBestsellers|IActionResult|count:int
OP|HomeController|+|GetNewestBooks|IActionResult|count:int
OP|HomeController|+|GetCategories|IActionResult|count:int
CLS|Controllers|WishlistController|controller|#DDEBF7|Route: /api/me/wishlist - PUT thêm, DELETE bỏ, GET ids
OP|WishlistController|+|GetWishlist|IActionResult|
OP|WishlistController|+|AddToWishlist|IActionResult|bookId:long
OP|WishlistController|+|RemoveFromWishlist|IActionResult|bookId:long
CLS|Controllers|CartController|controller|#DDEBF7|Route: /api/cart/* - giỏ hàng lưu Session
OP|CartController|+|GetCart|IActionResult|
OP|CartController|+|AddItem|IActionResult|request:AddCartItemRequest
OP|CartController|+|UpdateItem|IActionResult|bookId:long;request:UpdateCartItemRequest
OP|CartController|+|RemoveItem|IActionResult|bookId:long
OP|CartController|+|ApplyCoupon|IActionResult|request:ApplyCouponRequest
OP|CartController|+|RemoveCoupon|IActionResult|
OP|CartController|+|GetDiscount|IActionResult|
CLS|Controllers|CheckoutController|controller|#DDEBF7|Route: POST /api/orders + callback VNPAY/MOMO
OP|CheckoutController|+|Checkout|IActionResult|request:CheckoutRequest
OP|CheckoutController|+|VnPayReturn|IActionResult|query:string
OP|CheckoutController|+|MoMoCallback|IActionResult|payload:string
CLS|Controllers|MyOrderController|controller|#DDEBF7|Route: /api/me/orders/* - chỉ truy cập đơn của chính mình
OP|MyOrderController|+|GetMyOrders|IActionResult|
OP|MyOrderController|+|GetMyOrder|IActionResult|orderId:long
OP|MyOrderController|+|RequestCancellation|IActionResult|orderId:long
CLS|Controllers|AdminBookController|controller|#DDEBF7|Route: /api/admin/books/* (7 API)
OP|AdminBookController|+|GetList|IActionResult|q:string;page:int;pageSize:int
OP|AdminBookController|+|GetById|IActionResult|bookId:long
OP|AdminBookController|+|GetLookups|IActionResult|
OP|AdminBookController|+|Create|IActionResult|request:BookUpsertRequest
OP|AdminBookController|+|Update|IActionResult|bookId:long;request:BookUpsertRequest
OP|AdminBookController|+|Delete|IActionResult|bookId:long
OP|AdminBookController|+|UploadCover|IActionResult|bookId:long;file:Stream
CLS|Controllers|AdminCategoryController|controller|#DDEBF7|Route: /api/admin/categories/* (5 API)
OP|AdminCategoryController|+|GetList|IActionResult|q:string;page:int;pageSize:int
OP|AdminCategoryController|+|GetById|IActionResult|categoryId:int
OP|AdminCategoryController|+|Create|IActionResult|request:CategoryDto
OP|AdminCategoryController|+|Update|IActionResult|categoryId:int;request:CategoryDto
OP|AdminCategoryController|+|Delete|IActionResult|categoryId:int
CLS|Controllers|AdminAuthorController|controller|#DDEBF7|Route: /api/admin/authors/* (5 API)
OP|AdminAuthorController|+|GetList|IActionResult|q:string;page:int;pageSize:int
OP|AdminAuthorController|+|GetById|IActionResult|authorId:int
OP|AdminAuthorController|+|Create|IActionResult|request:AuthorDto
OP|AdminAuthorController|+|Update|IActionResult|authorId:int;request:AuthorDto
OP|AdminAuthorController|+|Delete|IActionResult|authorId:int
CLS|Controllers|AdminPublisherController|controller|#DDEBF7|Route: /api/admin/publishers/* (5 API)
OP|AdminPublisherController|+|GetList|IActionResult|q:string;page:int;pageSize:int
OP|AdminPublisherController|+|GetById|IActionResult|publisherId:int
OP|AdminPublisherController|+|Create|IActionResult|request:PublisherDto
OP|AdminPublisherController|+|Update|IActionResult|publisherId:int;request:PublisherDto
OP|AdminPublisherController|+|Delete|IActionResult|publisherId:int
CLS|Controllers|AdminCustomerController|controller|#DDEBF7|Route: /api/admin/customers/* - DELETE = khóa tài khoản (5 API)
OP|AdminCustomerController|+|GetList|IActionResult|q:string;page:int;pageSize:int
OP|AdminCustomerController|+|GetById|IActionResult|userId:long
OP|AdminCustomerController|+|Create|IActionResult|request:CustomerUpsertRequest
OP|AdminCustomerController|+|Update|IActionResult|userId:long;request:CustomerUpsertRequest
OP|AdminCustomerController|+|Delete|IActionResult|userId:long
CLS|Controllers|AdminCouponController|controller|#DDEBF7|Route: /api/admin/coupons/* (5 API)
OP|AdminCouponController|+|GetList|IActionResult|q:string;page:int;pageSize:int
OP|AdminCouponController|+|GetById|IActionResult|couponId:long
OP|AdminCouponController|+|Create|IActionResult|request:CouponUpsertRequest
OP|AdminCouponController|+|Update|IActionResult|couponId:long;request:CouponUpsertRequest
OP|AdminCouponController|+|Delete|IActionResult|couponId:long
CLS|Controllers|AdminPaymentMethodController|controller|#DDEBF7|Route: /api/admin/payment-methods/* (5 API)
OP|AdminPaymentMethodController|+|GetList|IActionResult|q:string;page:int;pageSize:int
OP|AdminPaymentMethodController|+|GetById|IActionResult|methodId:int
OP|AdminPaymentMethodController|+|Create|IActionResult|request:PaymentMethodDto
OP|AdminPaymentMethodController|+|Update|IActionResult|methodId:int;request:PaymentMethodDto
OP|AdminPaymentMethodController|+|Delete|IActionResult|methodId:int
CLS|Controllers|AdminOrderController|controller|#DDEBF7|Route: /api/admin/orders/* - kiểm soát chuyển trạng thái (4 API)
OP|AdminOrderController|+|GetList|IActionResult|orderCode:string;status:OrderStatus?;page:int;pageSize:int
OP|AdminOrderController|+|GetById|IActionResult|orderId:long
OP|AdminOrderController|+|UpdateStatus|IActionResult|orderId:long;request:OrderStatusUpdateRequest
OP|AdminOrderController|+|Cancel|IActionResult|orderId:long
CLS|Controllers|AdminReviewController|controller|#DDEBF7|Route: /api/admin/reviews/* - xóa mềm (3 API)
OP|AdminReviewController|+|GetList|IActionResult|keyword:string;page:int
OP|AdminReviewController|+|GetByBook|IActionResult|bookId:long;keyword:string;page:int
OP|AdminReviewController|+|Delete|IActionResult|reviewId:long
CLS|Controllers|DashboardController|controller|#DDEBF7|Route: /api/admin/dashboard/* (5 API)
OP|DashboardController|+|GetSummary|IActionResult|days:int
OP|DashboardController|+|GetOrdersByStatus|IActionResult|days:int
OP|DashboardController|+|GetTopSellingBooks|IActionResult|days:int
OP|DashboardController|+|GetLowStockBooks|IActionResult|
OP|DashboardController|+|GetRecentReviews|IActionResult|days:int
CLS|Controllers|ReportController|controller|#DDEBF7|Route: /api/admin/reports/* (2 API)
OP|ReportController|+|GetRevenue|IActionResult|fromDate:DateTime?;toDate:DateTime?
OP|ReportController|+|GetTopProducts|IActionResult|fromDate:DateTime?;toDate:DateTime?;top:int
CLS|External|GeminiClient|client|#E2EFDA|Google Gemini API - sinh mÃ´ táº£, tÃ³m táº¯t review, chatbot tÆ° váº¥n
OP|GeminiClient|+|generateText|string|prompt:string;model:string
OP|GeminiClient|+|generateContent|string|prompt:string;temperature:double
OP|GeminiClient|+|summarize|string|text:string
OP|GeminiClient|+|chat|string|messages:List<string>;context:string
CLS|Infra|BookStoreDbContext|infra|#E7E6E6|EF DbContext - Ã¡nh xáº¡ 18 entity, quáº£n lÃ½ transaction
ATTR|BookStoreDbContext|-|connectionString|string
OP|BookStoreDbContext|+|saveChanges|int|
OP|BookStoreDbContext|+|beginTransaction|void|
OP|BookStoreDbContext|+|commit|void|
OP|BookStoreDbContext|+|rollback|void|
OP|BookStoreDbContext|+|dispose|void|
CLS|Infra|GenericRepository<T>|infra|#E7E6E6|Repository pattern dÃ¹ng chung cho 18 entity
OP|GenericRepository<T>|+|getById|T|id:object
OP|GenericRepository<T>|+|getAll|List<T>|
OP|GenericRepository<T>|+|find|List<T>|predicate:Expression<Func<T,bool>>
OP|GenericRepository<T>|+|add|T|entity:T
OP|GenericRepository<T>|+|update|bool|entity:T
OP|GenericRepository<T>|+|delete|bool|entity:T
OP|GenericRepository<T>|+|query|IQueryable<T>|
CLS|Infra|UnitOfWork|infra|#E7E6E6|GÃ³i transaction + repository, Ä‘áº£m báº£o checkout nguyÃªn tá»­
OP|UnitOfWork|+|saveChanges|int|
OP|UnitOfWork|+|beginTransaction|void|
OP|UnitOfWork|+|commit|void|
OP|UnitOfWork|+|rollback|void|
OP|UnitOfWork|+|repository|GenericRepository<T>|entityType:Type
CLS|Infra|SessionManager|infra|#E7E6E6|Bá»c HttpContext.Session: login_acc, user_id, user_role, cart
OP|SessionManager|+|get|object|key:string
OP|SessionManager|+|set|void|key:string;value:object
OP|SessionManager|+|remove|void|key:string
OP|SessionManager|+|clear|void|
OP|SessionManager|+|getUser|User|
OP|SessionManager|+|setUser|void|user:User
CLS|Infra|ApiResultFactory|infra|#E7E6E6|Táº¡o FunctResult / ApiResponse theo báº£ng mÃ£ lá»—i
OP|ApiResultFactory|+|success|ApiResponse<object>|data:object
OP|ApiResultFactory|+|fail|ApiResponse<object>|errCode:int;message:string
OP|ApiResultFactory|+|notFound|ApiResponse<object>|message:string
OP|ApiResultFactory|+|notLogin|ApiResponse<object>|
REL|Role|User|1|0..*|has|association||
REL|User|Address|1|0..*|owns|composition||
REL|User|ShoppingCart|1|0..1|owns|composition||
REL|ShoppingCart|CartItem|1|0..*|contains|composition||
REL|Book|CartItem|1|0..*||association||
REL|User|Favorite|1|0..*||composition||
REL|Book|Favorite|1|0..*||association||
REL|Category|Book|0..1|0..*||association||
REL|Publisher|Book|0..1|0..*||association||
REL|Book|BookAuthor|1|0..*||composition||
REL|Author|BookAuthor|1|0..*||association||
REL|User|Order|0..1|0..*|places|association||
REL|PaymentMethod|Order|0..1|0..*||association||
REL|Order|OrderItem|1|1..*|contains|composition||
REL|Book|OrderItem|1|0..*||association||
REL|Order|Payment|1|0..*|has|composition||
REL|PaymentMethod|Payment|0..1|0..*||association||
REL|Coupon|CouponRedemption|1|0..*|redeemed|composition||
REL|Order|CouponRedemption|1|0..1||composition||
REL|User|CouponRedemption|1|0..*||association||
REL|Book|BookReview|1|0..*|has|composition||
REL|User|BookReview|1|0..*||association||
DEP|AuthService|User|
DEP|AuthService|Role|
DEP|UserService|User|
DEP|UserService|Address|
DEP|CategoryService|Category|
DEP|PublisherService|Publisher|
DEP|AuthorService|Author|
DEP|BookService|Book|
DEP|BookService|BookAuthor|
DEP|BookService|Category|
DEP|BookService|Publisher|
DEP|CartService|ShoppingCart|
DEP|CartService|CartItem|
DEP|CartService|Book|
DEP|WishlistService|Favorite|
DEP|WishlistService|Book|
DEP|OrderService|Order|
DEP|OrderService|OrderItem|
DEP|OrderService|User|
DEP|PaymentService|Payment|
DEP|PaymentService|Order|
DEP|PaymentService|PaymentMethod|
DEP|CouponService|Coupon|
DEP|CouponService|CouponRedemption|
DEP|CouponService|Order|
DEP|ReviewService|BookReview|
DEP|ReviewService|Book|
DEP|AuthService|EmailClient|
DEP|OrderService|EmailClient|
DEP|PaymentService|EmailClient|
DEP|PaymentService|VnPayClient|
DEP|PaymentService|MoMoClient|
DEP|BookService|FileStorageClient|
DEP|AccountController|AuthService|
DEP|ProfileController|UserService|
DEP|ProfileController|AuthService|
DEP|BookController|BookSearchService|
DEP|BookController|ReviewService|
DEP|HomeController|BookSearchService|
DEP|WishlistController|WishlistService|
DEP|CartController|CartService|
DEP|CartController|CouponService|
DEP|CheckoutController|OrderService|
DEP|CheckoutController|PaymentService|
DEP|CheckoutController|CartService|
DEP|MyOrderController|OrderService|
DEP|AdminBookController|BookService|
DEP|AdminBookController|FileStorageService|
DEP|AdminCategoryController|CategoryService|
DEP|AdminAuthorController|AuthorService|
DEP|AdminPublisherController|PublisherService|
DEP|AdminCustomerController|UserService|
DEP|AdminCouponController|CouponService|
DEP|AdminPaymentMethodController|PaymentMethodService|
DEP|AdminOrderController|OrderService|
DEP|AdminOrderController|ShipmentService|
DEP|AdminReviewController|ReviewService|
DEP|DashboardController|DashboardService|
DEP|ReportController|ReportService|
DEP|PaymentMethodService|PaymentMethod|
DEP|DashboardService|Book|
DEP|DashboardService|User|
DEP|DashboardService|Order|
DEP|DashboardService|BookReview|
DEP|ReportService|Order|
DEP|ReportService|OrderItem|
DEP|ReportService|Book|
DEP|BookSearchService|Book|
DEP|BookSearchService|Category|
DEP|BookSearchService|BookReview|
DEP|BookSearchService|Author|
DEP|ShipmentService|Order|
DEP|FileStorageService|Book|
DEP|EmailService|Order|
DEP|EmailService|Payment|
DEP|AiContentService|Book|
DEP|AiContentService|BookReview|
DEP|RecommendationService|Book|
DEP|RecommendationService|OrderItem|
DEP|RecommendationService|Favorite|
DEP|NotificationService|Order|
DEP|NotificationService|Payment|
DEP|SessionService|User|
DEP|SessionService|ShoppingCart|
DEP|SessionService|CartItem|
DEP|AiContentService|GeminiClient|
DEP|EmailService|EmailClient|
DEP|FileStorageService|FileStorageClient|
DEP|ShipmentService|EmailClient|
DEP|AuthService|SessionManager|
DEP|CartService|SessionService|
DEP|OrderService|UnitOfWork|
DEP|PaymentService|UnitOfWork|
DEP|CouponService|UnitOfWork|
DEP|BookStoreDbContext|User|
DEP|BookStoreDbContext|Book|
DEP|BookStoreDbContext|Order|
DEP|BookStoreDbContext|Coupon|
DEP|BookStoreDbContext|Payment|
DEP|BookStoreDbContext|BookReview|
DEP|BookStoreDbContext|Category|
DEP|BookStoreDbContext|Author|
DEP|GenericRepository<T>|BookStoreDbContext|
DEP|UnitOfWork|BookStoreDbContext|
DEP|UnitOfWork|GenericRepository<T>|
DEP|SessionManager|User|
DEP|ApiResultFactory|FunctResult|
DEP|ApiResultFactory|ApiResponse<T>|
DIAG|BookStore - Complete Class Diagram|4480|5644
BOX|BookStore - Complete Class Diagram|Enums|40|40|2280|510
BOX|BookStore - Complete Class Diagram|Models|40|578|2280|1827
BOX|BookStore - Complete Class Diagram|DTOs|40|2433|2280|3171
BOX|BookStore - Complete Class Diagram|Services|2360|40|2080|2241
BOX|BookStore - Complete Class Diagram|Controllers|2360|2309|2080|1536
BOX|BookStore - Complete Class Diagram|External|2360|3873|2080|606
BOX|BookStore - Complete Class Diagram|Infra|2360|4507|2080|711
SHP|BookStore - Complete Class Diagram|UserRole|70|108|538|120
SHP|BookStore - Complete Class Diagram|OrderStatus|630|108|538|225
SHP|BookStore - Complete Class Diagram|OrderPaymentStatus|1190|108|538|183
SHP|BookStore - Complete Class Diagram|ShipmentStatus|1750|108|538|183
SHP|BookStore - Complete Class Diagram|PaymentStatus|70|351|538|162
SHP|BookStore - Complete Class Diagram|CouponType|630|351|538|120
SHP|BookStore - Complete Class Diagram|PaymentMethodCode|1190|351|538|162
SHP|BookStore - Complete Class Diagram|BookSortOrder|1750|351|538|183
SHP|BookStore - Complete Class Diagram|Role|70|646|538|120
SHP|BookStore - Complete Class Diagram|User|630|646|538|225
SHP|BookStore - Complete Class Diagram|Address|1190|646|538|330
SHP|BookStore - Complete Class Diagram|Category|1750|646|538|204
SHP|BookStore - Complete Class Diagram|Publisher|70|994|538|183
SHP|BookStore - Complete Class Diagram|Author|630|994|538|183
SHP|BookStore - Complete Class Diagram|Book|1190|994|538|372
SHP|BookStore - Complete Class Diagram|BookAuthor|1750|994|538|120
SHP|BookStore - Complete Class Diagram|ShoppingCart|70|1384|538|141
SHP|BookStore - Complete Class Diagram|CartItem|630|1384|538|162
SHP|BookStore - Complete Class Diagram|Favorite|1190|1384|538|141
SHP|BookStore - Complete Class Diagram|PaymentMethod|1750|1384|538|141
SHP|BookStore - Complete Class Diagram|Order|70|1564|538|519
SHP|BookStore - Complete Class Diagram|OrderItem|630|1564|538|183
SHP|BookStore - Complete Class Diagram|Payment|1190|1564|538|267
SHP|BookStore - Complete Class Diagram|Coupon|1750|1564|538|267
SHP|BookStore - Complete Class Diagram|CouponRedemption|70|2101|538|204
SHP|BookStore - Complete Class Diagram|BookReview|630|2101|538|288
SHP|BookStore - Complete Class Diagram|RegisterRequest|70|2501|538|162
SHP|BookStore - Complete Class Diagram|LoginRequest|630|2501|538|120
SHP|BookStore - Complete Class Diagram|LoginResponse|1190|2501|538|183
SHP|BookStore - Complete Class Diagram|ChangePasswordRequest|1750|2501|538|141
SHP|BookStore - Complete Class Diagram|ForgotPasswordRequest|70|2702|538|141
SHP|BookStore - Complete Class Diagram|UpdateProfileRequest|630|2702|538|120
SHP|BookStore - Complete Class Diagram|AddressDto|1190|2702|538|225
SHP|BookStore - Complete Class Diagram|AddressRequest|1750|2702|538|183
SHP|BookStore - Complete Class Diagram|BookListQuery|70|2945|538|246
SHP|BookStore - Complete Class Diagram|BookListItemDto|630|2945|538|246
SHP|BookStore - Complete Class Diagram|BookDetailDto|1190|2945|538|330
SHP|BookStore - Complete Class Diagram|CategoryDto|1750|2945|538|141
SHP|BookStore - Complete Class Diagram|PublisherDto|70|3293|538|120
SHP|BookStore - Complete Class Diagram|AuthorDto|630|3293|538|120
SHP|BookStore - Complete Class Diagram|BookSearchSuggestionDto|1190|3293|538|183
SHP|BookStore - Complete Class Diagram|ReviewDto|1750|3293|538|246
SHP|BookStore - Complete Class Diagram|ReviewUpsertRequest|70|3557|538|141
SHP|BookStore - Complete Class Diagram|CartItemDto|630|3557|538|204
SHP|BookStore - Complete Class Diagram|CartDto|1190|3557|538|225
SHP|BookStore - Complete Class Diagram|AddCartItemRequest|1750|3557|538|120
SHP|BookStore - Complete Class Diagram|UpdateCartItemRequest|70|3800|538|99
SHP|BookStore - Complete Class Diagram|ApplyCouponRequest|630|3800|538|99
SHP|BookStore - Complete Class Diagram|CartSummaryDto|1190|3800|538|204
SHP|BookStore - Complete Class Diagram|CheckoutRequest|1750|3800|538|225
SHP|BookStore - Complete Class Diagram|OrderDto|70|4043|538|393
SHP|BookStore - Complete Class Diagram|OrderItemDto|630|4043|538|246
SHP|BookStore - Complete Class Diagram|OrderDetailDto|1190|4043|538|225
SHP|BookStore - Complete Class Diagram|OrderStatusUpdateRequest|1750|4043|538|99
SHP|BookStore - Complete Class Diagram|CancelOrderRequest|70|4454|538|99
SHP|BookStore - Complete Class Diagram|PagedResult<T>|630|4454|538|162
SHP|BookStore - Complete Class Diagram|ApiResponse<T>|1190|4454|538|141
SHP|BookStore - Complete Class Diagram|FunctResult|1750|4454|538|141
SHP|BookStore - Complete Class Diagram|DashboardSummaryDto|70|4634|538|162
SHP|BookStore - Complete Class Diagram|OrdersByStatusDto|630|4634|538|120
SHP|BookStore - Complete Class Diagram|TopSellingBookDto|1190|4634|538|183
SHP|BookStore - Complete Class Diagram|LowStockBookDto|1750|4634|538|162
SHP|BookStore - Complete Class Diagram|RecentReviewDto|70|4835|538|162
SHP|BookStore - Complete Class Diagram|RevenueReportDto|630|4835|538|183
SHP|BookStore - Complete Class Diagram|RevenueChartDto|1190|4835|538|120
SHP|BookStore - Complete Class Diagram|TopProductDto|1750|4835|538|162
SHP|BookStore - Complete Class Diagram|BookUpsertRequest|70|5036|538|330
SHP|BookStore - Complete Class Diagram|CouponDto|630|5036|538|267
SHP|BookStore - Complete Class Diagram|CouponUpsertRequest|1190|5036|538|204
SHP|BookStore - Complete Class Diagram|PaymentMethodDto|1750|5036|538|141
SHP|BookStore - Complete Class Diagram|CustomerDto|70|5384|538|204
SHP|BookStore - Complete Class Diagram|CustomerUpsertRequest|630|5384|538|183
SHP|BookStore - Complete Class Diagram|LookupDto|1190|5384|538|120
SHP|BookStore - Complete Class Diagram|LookupBundleDto|1750|5384|538|141
SHP|BookStore - Complete Class Diagram|AuthService|2390|108|658|225
SHP|BookStore - Complete Class Diagram|UserService|3070|108|658|351
SHP|BookStore - Complete Class Diagram|CategoryService|3750|108|658|183
SHP|BookStore - Complete Class Diagram|PublisherService|2390|477|658|183
SHP|BookStore - Complete Class Diagram|AuthorService|3070|477|658|183
SHP|BookStore - Complete Class Diagram|BookService|3750|477|658|351
SHP|BookStore - Complete Class Diagram|CartService|2390|846|658|183
SHP|BookStore - Complete Class Diagram|OrderService|3070|846|658|309
SHP|BookStore - Complete Class Diagram|PaymentService|3750|846|658|246
SHP|BookStore - Complete Class Diagram|CouponService|2390|1173|658|246
SHP|BookStore - Complete Class Diagram|ReviewService|3070|1173|658|267
SHP|BookStore - Complete Class Diagram|WishlistService|3750|1173|658|162
SHP|BookStore - Complete Class Diagram|PaymentMethodService|2390|1458|658|183
SHP|BookStore - Complete Class Diagram|DashboardService|3070|1458|658|183
SHP|BookStore - Complete Class Diagram|ReportService|3750|1458|658|120
SHP|BookStore - Complete Class Diagram|BookSearchService|2390|1659|658|204
SHP|BookStore - Complete Class Diagram|ShipmentService|3070|1659|658|141
SHP|BookStore - Complete Class Diagram|FileStorageService|3750|1659|658|141
SHP|BookStore - Complete Class Diagram|EmailService|2390|1881|658|162
SHP|BookStore - Complete Class Diagram|AiContentService|3070|1881|658|141
SHP|BookStore - Complete Class Diagram|RecommendationService|3750|1881|658|120
SHP|BookStore - Complete Class Diagram|NotificationService|2390|2061|658|120
SHP|BookStore - Complete Class Diagram|SessionService|3070|2061|658|204
SHP|BookStore - Complete Class Diagram|AccountController|2390|2377|658|162
SHP|BookStore - Complete Class Diagram|ProfileController|3070|2377|658|225
SHP|BookStore - Complete Class Diagram|BookController|3750|2377|658|162
SHP|BookStore - Complete Class Diagram|HomeController|2390|2620|658|141
SHP|BookStore - Complete Class Diagram|WishlistController|3070|2620|658|141
SHP|BookStore - Complete Class Diagram|CartController|3750|2620|658|225
SHP|BookStore - Complete Class Diagram|CheckoutController|2390|2863|658|141
SHP|BookStore - Complete Class Diagram|MyOrderController|3070|2863|658|141
SHP|BookStore - Complete Class Diagram|AdminBookController|3750|2863|658|225
SHP|BookStore - Complete Class Diagram|AdminCategoryController|2390|3106|658|183
SHP|BookStore - Complete Class Diagram|AdminAuthorController|3070|3106|658|183
SHP|BookStore - Complete Class Diagram|AdminPublisherController|3750|3106|658|183
SHP|BookStore - Complete Class Diagram|AdminCustomerController|2390|3307|658|183
SHP|BookStore - Complete Class Diagram|AdminCouponController|3070|3307|658|183
SHP|BookStore - Complete Class Diagram|AdminPaymentMethodController|3750|3307|658|183
SHP|BookStore - Complete Class Diagram|AdminOrderController|2390|3508|658|162
SHP|BookStore - Complete Class Diagram|AdminReviewController|3070|3508|658|141
SHP|BookStore - Complete Class Diagram|DashboardController|3750|3508|658|183
SHP|BookStore - Complete Class Diagram|ReportController|2390|3709|658|120
SHP|BookStore - Complete Class Diagram|VnPayClient|2390|3941|999|162
SHP|BookStore - Complete Class Diagram|MoMoClient|3411|3941|999|162
SHP|BookStore - Complete Class Diagram|EmailClient|2390|4121|999|162
SHP|BookStore - Complete Class Diagram|FileStorageClient|3411|4121|999|141
SHP|BookStore - Complete Class Diagram|GeminiClient|2390|4301|999|162
SHP|BookStore - Complete Class Diagram|BookStoreDbContext|2390|4575|999|204
SHP|BookStore - Complete Class Diagram|GenericRepository<T>|3411|4575|999|225
SHP|BookStore - Complete Class Diagram|UnitOfWork|2390|4818|999|183
SHP|BookStore - Complete Class Diagram|SessionManager|3411|4818|999|204
SHP|BookStore - Complete Class Diagram|ApiResultFactory|2390|5040|999|162
DDEP|BookStore - Complete Class Diagram|AuthService|User
DDEP|BookStore - Complete Class Diagram|AuthService|Role
DDEP|BookStore - Complete Class Diagram|UserService|User
DDEP|BookStore - Complete Class Diagram|UserService|Address
DDEP|BookStore - Complete Class Diagram|CategoryService|Category
DDEP|BookStore - Complete Class Diagram|PublisherService|Publisher
DDEP|BookStore - Complete Class Diagram|AuthorService|Author
DDEP|BookStore - Complete Class Diagram|BookService|Book
DDEP|BookStore - Complete Class Diagram|BookService|BookAuthor
DDEP|BookStore - Complete Class Diagram|BookService|Category
DDEP|BookStore - Complete Class Diagram|BookService|Publisher
DDEP|BookStore - Complete Class Diagram|CartService|ShoppingCart
DDEP|BookStore - Complete Class Diagram|CartService|CartItem
DDEP|BookStore - Complete Class Diagram|CartService|Book
DDEP|BookStore - Complete Class Diagram|WishlistService|Favorite
DDEP|BookStore - Complete Class Diagram|WishlistService|Book
DDEP|BookStore - Complete Class Diagram|OrderService|Order
DDEP|BookStore - Complete Class Diagram|OrderService|OrderItem
DDEP|BookStore - Complete Class Diagram|OrderService|User
DDEP|BookStore - Complete Class Diagram|PaymentService|Payment
DDEP|BookStore - Complete Class Diagram|PaymentService|Order
DDEP|BookStore - Complete Class Diagram|PaymentService|PaymentMethod
DDEP|BookStore - Complete Class Diagram|CouponService|Coupon
DDEP|BookStore - Complete Class Diagram|CouponService|CouponRedemption
DDEP|BookStore - Complete Class Diagram|CouponService|Order
DDEP|BookStore - Complete Class Diagram|ReviewService|BookReview
DDEP|BookStore - Complete Class Diagram|ReviewService|Book
DDEP|BookStore - Complete Class Diagram|AuthService|EmailClient
DDEP|BookStore - Complete Class Diagram|OrderService|EmailClient
DDEP|BookStore - Complete Class Diagram|PaymentService|EmailClient
DDEP|BookStore - Complete Class Diagram|PaymentService|VnPayClient
DDEP|BookStore - Complete Class Diagram|PaymentService|MoMoClient
DDEP|BookStore - Complete Class Diagram|BookService|FileStorageClient
DDEP|BookStore - Complete Class Diagram|AccountController|AuthService
DDEP|BookStore - Complete Class Diagram|ProfileController|UserService
DDEP|BookStore - Complete Class Diagram|ProfileController|AuthService
DDEP|BookStore - Complete Class Diagram|BookController|BookSearchService
DDEP|BookStore - Complete Class Diagram|BookController|ReviewService
DDEP|BookStore - Complete Class Diagram|HomeController|BookSearchService
DDEP|BookStore - Complete Class Diagram|WishlistController|WishlistService
DDEP|BookStore - Complete Class Diagram|CartController|CartService
DDEP|BookStore - Complete Class Diagram|CartController|CouponService
DDEP|BookStore - Complete Class Diagram|CheckoutController|OrderService
DDEP|BookStore - Complete Class Diagram|CheckoutController|PaymentService
DDEP|BookStore - Complete Class Diagram|CheckoutController|CartService
DDEP|BookStore - Complete Class Diagram|MyOrderController|OrderService
DDEP|BookStore - Complete Class Diagram|AdminBookController|BookService
DDEP|BookStore - Complete Class Diagram|AdminBookController|FileStorageService
DDEP|BookStore - Complete Class Diagram|AdminCategoryController|CategoryService
DDEP|BookStore - Complete Class Diagram|AdminAuthorController|AuthorService
DDEP|BookStore - Complete Class Diagram|AdminPublisherController|PublisherService
DDEP|BookStore - Complete Class Diagram|AdminCustomerController|UserService
DDEP|BookStore - Complete Class Diagram|AdminCouponController|CouponService
DDEP|BookStore - Complete Class Diagram|AdminPaymentMethodController|PaymentMethodService
DDEP|BookStore - Complete Class Diagram|AdminOrderController|OrderService
DDEP|BookStore - Complete Class Diagram|AdminOrderController|ShipmentService
DDEP|BookStore - Complete Class Diagram|AdminReviewController|ReviewService
DDEP|BookStore - Complete Class Diagram|DashboardController|DashboardService
DDEP|BookStore - Complete Class Diagram|ReportController|ReportService
DDEP|BookStore - Complete Class Diagram|PaymentMethodService|PaymentMethod
DDEP|BookStore - Complete Class Diagram|DashboardService|Book
DDEP|BookStore - Complete Class Diagram|DashboardService|User
DDEP|BookStore - Complete Class Diagram|DashboardService|Order
DDEP|BookStore - Complete Class Diagram|DashboardService|BookReview
DDEP|BookStore - Complete Class Diagram|ReportService|Order
DDEP|BookStore - Complete Class Diagram|ReportService|OrderItem
DDEP|BookStore - Complete Class Diagram|ReportService|Book
DDEP|BookStore - Complete Class Diagram|BookSearchService|Book
DDEP|BookStore - Complete Class Diagram|BookSearchService|Category
DDEP|BookStore - Complete Class Diagram|BookSearchService|BookReview
DDEP|BookStore - Complete Class Diagram|BookSearchService|Author
DDEP|BookStore - Complete Class Diagram|ShipmentService|Order
DDEP|BookStore - Complete Class Diagram|FileStorageService|Book
DDEP|BookStore - Complete Class Diagram|EmailService|Order
DDEP|BookStore - Complete Class Diagram|EmailService|Payment
DDEP|BookStore - Complete Class Diagram|AiContentService|Book
DDEP|BookStore - Complete Class Diagram|AiContentService|BookReview
DDEP|BookStore - Complete Class Diagram|RecommendationService|Book
DDEP|BookStore - Complete Class Diagram|RecommendationService|OrderItem
DDEP|BookStore - Complete Class Diagram|RecommendationService|Favorite
DDEP|BookStore - Complete Class Diagram|NotificationService|Order
DDEP|BookStore - Complete Class Diagram|NotificationService|Payment
DDEP|BookStore - Complete Class Diagram|SessionService|User
DDEP|BookStore - Complete Class Diagram|SessionService|ShoppingCart
DDEP|BookStore - Complete Class Diagram|SessionService|CartItem
DDEP|BookStore - Complete Class Diagram|AiContentService|GeminiClient
DDEP|BookStore - Complete Class Diagram|EmailService|EmailClient
DDEP|BookStore - Complete Class Diagram|FileStorageService|FileStorageClient
DDEP|BookStore - Complete Class Diagram|ShipmentService|EmailClient
DDEP|BookStore - Complete Class Diagram|AuthService|SessionManager
DDEP|BookStore - Complete Class Diagram|CartService|SessionService
DDEP|BookStore - Complete Class Diagram|OrderService|UnitOfWork
DDEP|BookStore - Complete Class Diagram|PaymentService|UnitOfWork
DDEP|BookStore - Complete Class Diagram|CouponService|UnitOfWork
DDEP|BookStore - Complete Class Diagram|BookStoreDbContext|User
DDEP|BookStore - Complete Class Diagram|BookStoreDbContext|Book
DDEP|BookStore - Complete Class Diagram|BookStoreDbContext|Order
DDEP|BookStore - Complete Class Diagram|BookStoreDbContext|Coupon
DDEP|BookStore - Complete Class Diagram|BookStoreDbContext|Payment
DDEP|BookStore - Complete Class Diagram|BookStoreDbContext|BookReview
DDEP|BookStore - Complete Class Diagram|BookStoreDbContext|Category
DDEP|BookStore - Complete Class Diagram|BookStoreDbContext|Author
DDEP|BookStore - Complete Class Diagram|GenericRepository<T>|BookStoreDbContext
DDEP|BookStore - Complete Class Diagram|UnitOfWork|BookStoreDbContext
DDEP|BookStore - Complete Class Diagram|UnitOfWork|GenericRepository<T>
DDEP|BookStore - Complete Class Diagram|SessionManager|User
DDEP|BookStore - Complete Class Diagram|ApiResultFactory|FunctResult
DDEP|BookStore - Complete Class Diagram|ApiResultFactory|ApiResponse<T>
DREL|BookStore - Complete Class Diagram|Role|User
DREL|BookStore - Complete Class Diagram|User|Address
DREL|BookStore - Complete Class Diagram|User|ShoppingCart
DREL|BookStore - Complete Class Diagram|ShoppingCart|CartItem
DREL|BookStore - Complete Class Diagram|Book|CartItem
DREL|BookStore - Complete Class Diagram|User|Favorite
DREL|BookStore - Complete Class Diagram|Book|Favorite
DREL|BookStore - Complete Class Diagram|Category|Book
DREL|BookStore - Complete Class Diagram|Publisher|Book
DREL|BookStore - Complete Class Diagram|Book|BookAuthor
DREL|BookStore - Complete Class Diagram|Author|BookAuthor
DREL|BookStore - Complete Class Diagram|User|Order
DREL|BookStore - Complete Class Diagram|PaymentMethod|Order
DREL|BookStore - Complete Class Diagram|Order|OrderItem
DREL|BookStore - Complete Class Diagram|Book|OrderItem
DREL|BookStore - Complete Class Diagram|Order|Payment
DREL|BookStore - Complete Class Diagram|PaymentMethod|Payment
DREL|BookStore - Complete Class Diagram|Coupon|CouponRedemption
DREL|BookStore - Complete Class Diagram|Order|CouponRedemption
DREL|BookStore - Complete Class Diagram|User|CouponRedemption
DREL|BookStore - Complete Class Diagram|Book|BookReview
DREL|BookStore - Complete Class Diagram|User|BookReview
DIAG|BookStore - Domain Model (18 entities)|2380|2445
BOX|BookStore - Domain Model (18 entities)|Enums|40|40|2300|510
BOX|BookStore - Domain Model (18 entities)|Models|40|578|2300|1827
SHP|BookStore - Domain Model (18 entities)|UserRole|70|108|543|120
SHP|BookStore - Domain Model (18 entities)|OrderStatus|635|108|543|225
SHP|BookStore - Domain Model (18 entities)|OrderPaymentStatus|1200|108|543|183
SHP|BookStore - Domain Model (18 entities)|ShipmentStatus|1765|108|543|183
SHP|BookStore - Domain Model (18 entities)|PaymentStatus|70|351|543|162
SHP|BookStore - Domain Model (18 entities)|CouponType|635|351|543|120
SHP|BookStore - Domain Model (18 entities)|PaymentMethodCode|1200|351|543|162
SHP|BookStore - Domain Model (18 entities)|BookSortOrder|1765|351|543|183
SHP|BookStore - Domain Model (18 entities)|Role|70|646|543|120
SHP|BookStore - Domain Model (18 entities)|User|635|646|543|225
SHP|BookStore - Domain Model (18 entities)|Address|1200|646|543|330
SHP|BookStore - Domain Model (18 entities)|Category|1765|646|543|204
SHP|BookStore - Domain Model (18 entities)|Publisher|70|994|543|183
SHP|BookStore - Domain Model (18 entities)|Author|635|994|543|183
SHP|BookStore - Domain Model (18 entities)|Book|1200|994|543|372
SHP|BookStore - Domain Model (18 entities)|BookAuthor|1765|994|543|120
SHP|BookStore - Domain Model (18 entities)|ShoppingCart|70|1384|543|141
SHP|BookStore - Domain Model (18 entities)|CartItem|635|1384|543|162
SHP|BookStore - Domain Model (18 entities)|Favorite|1200|1384|543|141
SHP|BookStore - Domain Model (18 entities)|PaymentMethod|1765|1384|543|141
SHP|BookStore - Domain Model (18 entities)|Order|70|1564|543|519
SHP|BookStore - Domain Model (18 entities)|OrderItem|635|1564|543|183
SHP|BookStore - Domain Model (18 entities)|Payment|1200|1564|543|267
SHP|BookStore - Domain Model (18 entities)|Coupon|1765|1564|543|267
SHP|BookStore - Domain Model (18 entities)|CouponRedemption|70|2101|543|204
SHP|BookStore - Domain Model (18 entities)|BookReview|635|2101|543|288
DREL|BookStore - Domain Model (18 entities)|Role|User
DREL|BookStore - Domain Model (18 entities)|User|Address
DREL|BookStore - Domain Model (18 entities)|User|ShoppingCart
DREL|BookStore - Domain Model (18 entities)|ShoppingCart|CartItem
DREL|BookStore - Domain Model (18 entities)|Book|CartItem
DREL|BookStore - Domain Model (18 entities)|User|Favorite
DREL|BookStore - Domain Model (18 entities)|Book|Favorite
DREL|BookStore - Domain Model (18 entities)|Category|Book
DREL|BookStore - Domain Model (18 entities)|Publisher|Book
DREL|BookStore - Domain Model (18 entities)|Book|BookAuthor
DREL|BookStore - Domain Model (18 entities)|Author|BookAuthor
DREL|BookStore - Domain Model (18 entities)|User|Order
DREL|BookStore - Domain Model (18 entities)|PaymentMethod|Order
DREL|BookStore - Domain Model (18 entities)|Order|OrderItem
DREL|BookStore - Domain Model (18 entities)|Book|OrderItem
DREL|BookStore - Domain Model (18 entities)|Order|Payment
DREL|BookStore - Domain Model (18 entities)|PaymentMethod|Payment
DREL|BookStore - Domain Model (18 entities)|Coupon|CouponRedemption
DREL|BookStore - Domain Model (18 entities)|Order|CouponRedemption
DREL|BookStore - Domain Model (18 entities)|User|CouponRedemption
DREL|BookStore - Domain Model (18 entities)|Book|BookReview
DREL|BookStore - Domain Model (18 entities)|User|BookReview
DIAG|BookStore - DTOs & Contracts|2480|3387
BOX|BookStore - DTOs & Contracts|Enums|40|40|2400|510
BOX|BookStore - DTOs & Contracts|DTOs|40|578|2400|2769
SHP|BookStore - DTOs & Contracts|UserRole|70|108|568|120
SHP|BookStore - DTOs & Contracts|OrderStatus|660|108|568|225
SHP|BookStore - DTOs & Contracts|OrderPaymentStatus|1250|108|568|183
SHP|BookStore - DTOs & Contracts|ShipmentStatus|1840|108|568|183
SHP|BookStore - DTOs & Contracts|PaymentStatus|70|351|568|162
SHP|BookStore - DTOs & Contracts|CouponType|660|351|568|120
SHP|BookStore - DTOs & Contracts|PaymentMethodCode|1250|351|568|162
SHP|BookStore - DTOs & Contracts|BookSortOrder|1840|351|568|183
SHP|BookStore - DTOs & Contracts|RegisterRequest|70|646|450|162
SHP|BookStore - DTOs & Contracts|LoginRequest|542|646|450|120
SHP|BookStore - DTOs & Contracts|LoginResponse|1014|646|450|183
SHP|BookStore - DTOs & Contracts|ChangePasswordRequest|1486|646|450|141
SHP|BookStore - DTOs & Contracts|ForgotPasswordRequest|1958|646|450|141
SHP|BookStore - DTOs & Contracts|UpdateProfileRequest|70|847|450|120
SHP|BookStore - DTOs & Contracts|AddressDto|542|847|450|225
SHP|BookStore - DTOs & Contracts|AddressRequest|1014|847|450|183
SHP|BookStore - DTOs & Contracts|BookListQuery|1486|847|450|246
SHP|BookStore - DTOs & Contracts|BookListItemDto|1958|847|450|246
SHP|BookStore - DTOs & Contracts|BookDetailDto|70|1111|450|330
SHP|BookStore - DTOs & Contracts|CategoryDto|542|1111|450|141
SHP|BookStore - DTOs & Contracts|PublisherDto|1014|1111|450|120
SHP|BookStore - DTOs & Contracts|AuthorDto|1486|1111|450|120
SHP|BookStore - DTOs & Contracts|BookSearchSuggestionDto|1958|1111|450|183
SHP|BookStore - DTOs & Contracts|ReviewDto|70|1459|450|246
SHP|BookStore - DTOs & Contracts|ReviewUpsertRequest|542|1459|450|141
SHP|BookStore - DTOs & Contracts|CartItemDto|1014|1459|450|204
SHP|BookStore - DTOs & Contracts|CartDto|1486|1459|450|225
SHP|BookStore - DTOs & Contracts|AddCartItemRequest|1958|1459|450|120
SHP|BookStore - DTOs & Contracts|UpdateCartItemRequest|70|1723|450|99
SHP|BookStore - DTOs & Contracts|ApplyCouponRequest|542|1723|450|99
SHP|BookStore - DTOs & Contracts|CartSummaryDto|1014|1723|450|204
SHP|BookStore - DTOs & Contracts|CheckoutRequest|1486|1723|450|225
SHP|BookStore - DTOs & Contracts|OrderDto|1958|1723|450|393
SHP|BookStore - DTOs & Contracts|OrderItemDto|70|2134|450|246
SHP|BookStore - DTOs & Contracts|OrderDetailDto|542|2134|450|225
SHP|BookStore - DTOs & Contracts|OrderStatusUpdateRequest|1014|2134|450|99
SHP|BookStore - DTOs & Contracts|CancelOrderRequest|1486|2134|450|99
SHP|BookStore - DTOs & Contracts|PagedResult<T>|1958|2134|450|162
SHP|BookStore - DTOs & Contracts|ApiResponse<T>|70|2398|450|141
SHP|BookStore - DTOs & Contracts|FunctResult|542|2398|450|141
SHP|BookStore - DTOs & Contracts|DashboardSummaryDto|1014|2398|450|162
SHP|BookStore - DTOs & Contracts|OrdersByStatusDto|1486|2398|450|120
SHP|BookStore - DTOs & Contracts|TopSellingBookDto|1958|2398|450|183
SHP|BookStore - DTOs & Contracts|LowStockBookDto|70|2599|450|162
SHP|BookStore - DTOs & Contracts|RecentReviewDto|542|2599|450|162
SHP|BookStore - DTOs & Contracts|RevenueReportDto|1014|2599|450|183
SHP|BookStore - DTOs & Contracts|RevenueChartDto|1486|2599|450|120
SHP|BookStore - DTOs & Contracts|TopProductDto|1958|2599|450|162
SHP|BookStore - DTOs & Contracts|BookUpsertRequest|70|2800|450|330
SHP|BookStore - DTOs & Contracts|CouponDto|542|2800|450|267
SHP|BookStore - DTOs & Contracts|CouponUpsertRequest|1014|2800|450|204
SHP|BookStore - DTOs & Contracts|PaymentMethodDto|1486|2800|450|141
SHP|BookStore - DTOs & Contracts|CustomerDto|1958|2800|450|204
SHP|BookStore - DTOs & Contracts|CustomerUpsertRequest|70|3148|450|183
SHP|BookStore - DTOs & Contracts|LookupDto|542|3148|450|120
SHP|BookStore - DTOs & Contracts|LookupBundleDto|1014|3148|450|141
DIAG|BookStore - Services & Controllers Architecture|2680|4624
BOX|BookStore - Services & Controllers Architecture|Controllers|40|40|2600|1536
BOX|BookStore - Services & Controllers Architecture|Services|40|1604|2600|2241
BOX|BookStore - Services & Controllers Architecture|External|40|3873|1260|606
BOX|BookStore - Services & Controllers Architecture|Infra|1360|3873|1280|711
SHP|BookStore - Services & Controllers Architecture|AccountController|70|108|832|162
SHP|BookStore - Services & Controllers Architecture|ProfileController|924|108|832|225
SHP|BookStore - Services & Controllers Architecture|BookController|1778|108|832|162
SHP|BookStore - Services & Controllers Architecture|HomeController|70|351|832|141
SHP|BookStore - Services & Controllers Architecture|WishlistController|924|351|832|141
SHP|BookStore - Services & Controllers Architecture|CartController|1778|351|832|225
SHP|BookStore - Services & Controllers Architecture|CheckoutController|70|594|832|141
SHP|BookStore - Services & Controllers Architecture|MyOrderController|924|594|832|141
SHP|BookStore - Services & Controllers Architecture|AdminBookController|1778|594|832|225
SHP|BookStore - Services & Controllers Architecture|AdminCategoryController|70|837|832|183
SHP|BookStore - Services & Controllers Architecture|AdminAuthorController|924|837|832|183
SHP|BookStore - Services & Controllers Architecture|AdminPublisherController|1778|837|832|183
SHP|BookStore - Services & Controllers Architecture|AdminCustomerController|70|1038|832|183
SHP|BookStore - Services & Controllers Architecture|AdminCouponController|924|1038|832|183
SHP|BookStore - Services & Controllers Architecture|AdminPaymentMethodController|1778|1038|832|183
SHP|BookStore - Services & Controllers Architecture|AdminOrderController|70|1239|832|162
SHP|BookStore - Services & Controllers Architecture|AdminReviewController|924|1239|832|141
SHP|BookStore - Services & Controllers Architecture|DashboardController|1778|1239|832|183
SHP|BookStore - Services & Controllers Architecture|ReportController|70|1440|832|120
SHP|BookStore - Services & Controllers Architecture|AuthService|70|1672|832|225
SHP|BookStore - Services & Controllers Architecture|UserService|924|1672|832|351
SHP|BookStore - Services & Controllers Architecture|CategoryService|1778|1672|832|183
SHP|BookStore - Services & Controllers Architecture|PublisherService|70|2041|832|183
SHP|BookStore - Services & Controllers Architecture|AuthorService|924|2041|832|183
SHP|BookStore - Services & Controllers Architecture|BookService|1778|2041|832|351
SHP|BookStore - Services & Controllers Architecture|CartService|70|2410|832|183
SHP|BookStore - Services & Controllers Architecture|OrderService|924|2410|832|309
SHP|BookStore - Services & Controllers Architecture|PaymentService|1778|2410|832|246
SHP|BookStore - Services & Controllers Architecture|CouponService|70|2737|832|246
SHP|BookStore - Services & Controllers Architecture|ReviewService|924|2737|832|267
SHP|BookStore - Services & Controllers Architecture|WishlistService|1778|2737|832|162
SHP|BookStore - Services & Controllers Architecture|PaymentMethodService|70|3022|832|183
SHP|BookStore - Services & Controllers Architecture|DashboardService|924|3022|832|183
SHP|BookStore - Services & Controllers Architecture|ReportService|1778|3022|832|120
SHP|BookStore - Services & Controllers Architecture|BookSearchService|70|3223|832|204
SHP|BookStore - Services & Controllers Architecture|ShipmentService|924|3223|832|141
SHP|BookStore - Services & Controllers Architecture|FileStorageService|1778|3223|832|141
SHP|BookStore - Services & Controllers Architecture|EmailService|70|3445|832|162
SHP|BookStore - Services & Controllers Architecture|AiContentService|924|3445|832|141
SHP|BookStore - Services & Controllers Architecture|RecommendationService|1778|3445|832|120
SHP|BookStore - Services & Controllers Architecture|NotificationService|70|3625|832|120
SHP|BookStore - Services & Controllers Architecture|SessionService|924|3625|832|204
SHP|BookStore - Services & Controllers Architecture|VnPayClient|70|3941|589|162
SHP|BookStore - Services & Controllers Architecture|MoMoClient|681|3941|589|162
SHP|BookStore - Services & Controllers Architecture|EmailClient|70|4121|589|162
SHP|BookStore - Services & Controllers Architecture|FileStorageClient|681|4121|589|141
SHP|BookStore - Services & Controllers Architecture|GeminiClient|70|4301|589|162
SHP|BookStore - Services & Controllers Architecture|BookStoreDbContext|1390|3941|599|204
SHP|BookStore - Services & Controllers Architecture|GenericRepository<T>|2011|3941|599|225
SHP|BookStore - Services & Controllers Architecture|UnitOfWork|1390|4184|599|183
SHP|BookStore - Services & Controllers Architecture|SessionManager|2011|4184|599|204
SHP|BookStore - Services & Controllers Architecture|ApiResultFactory|1390|4406|599|162
DDEP|BookStore - Services & Controllers Architecture|AuthService|EmailClient
DDEP|BookStore - Services & Controllers Architecture|OrderService|EmailClient
DDEP|BookStore - Services & Controllers Architecture|PaymentService|EmailClient
DDEP|BookStore - Services & Controllers Architecture|PaymentService|VnPayClient
DDEP|BookStore - Services & Controllers Architecture|PaymentService|MoMoClient
DDEP|BookStore - Services & Controllers Architecture|BookService|FileStorageClient
DDEP|BookStore - Services & Controllers Architecture|AccountController|AuthService
DDEP|BookStore - Services & Controllers Architecture|ProfileController|UserService
DDEP|BookStore - Services & Controllers Architecture|ProfileController|AuthService
DDEP|BookStore - Services & Controllers Architecture|BookController|BookSearchService
DDEP|BookStore - Services & Controllers Architecture|BookController|ReviewService
DDEP|BookStore - Services & Controllers Architecture|HomeController|BookSearchService
DDEP|BookStore - Services & Controllers Architecture|WishlistController|WishlistService
DDEP|BookStore - Services & Controllers Architecture|CartController|CartService
DDEP|BookStore - Services & Controllers Architecture|CartController|CouponService
DDEP|BookStore - Services & Controllers Architecture|CheckoutController|OrderService
DDEP|BookStore - Services & Controllers Architecture|CheckoutController|PaymentService
DDEP|BookStore - Services & Controllers Architecture|CheckoutController|CartService
DDEP|BookStore - Services & Controllers Architecture|MyOrderController|OrderService
DDEP|BookStore - Services & Controllers Architecture|AdminBookController|BookService
DDEP|BookStore - Services & Controllers Architecture|AdminBookController|FileStorageService
DDEP|BookStore - Services & Controllers Architecture|AdminCategoryController|CategoryService
DDEP|BookStore - Services & Controllers Architecture|AdminAuthorController|AuthorService
DDEP|BookStore - Services & Controllers Architecture|AdminPublisherController|PublisherService
DDEP|BookStore - Services & Controllers Architecture|AdminCustomerController|UserService
DDEP|BookStore - Services & Controllers Architecture|AdminCouponController|CouponService
DDEP|BookStore - Services & Controllers Architecture|AdminPaymentMethodController|PaymentMethodService
DDEP|BookStore - Services & Controllers Architecture|AdminOrderController|OrderService
DDEP|BookStore - Services & Controllers Architecture|AdminOrderController|ShipmentService
DDEP|BookStore - Services & Controllers Architecture|AdminReviewController|ReviewService
DDEP|BookStore - Services & Controllers Architecture|DashboardController|DashboardService
DDEP|BookStore - Services & Controllers Architecture|ReportController|ReportService
DDEP|BookStore - Services & Controllers Architecture|AiContentService|GeminiClient
DDEP|BookStore - Services & Controllers Architecture|EmailService|EmailClient
DDEP|BookStore - Services & Controllers Architecture|FileStorageService|FileStorageClient
DDEP|BookStore - Services & Controllers Architecture|ShipmentService|EmailClient
DDEP|BookStore - Services & Controllers Architecture|AuthService|SessionManager
DDEP|BookStore - Services & Controllers Architecture|CartService|SessionService
DDEP|BookStore - Services & Controllers Architecture|OrderService|UnitOfWork
DDEP|BookStore - Services & Controllers Architecture|PaymentService|UnitOfWork
DDEP|BookStore - Services & Controllers Architecture|CouponService|UnitOfWork
DDEP|BookStore - Services & Controllers Architecture|GenericRepository<T>|BookStoreDbContext
DDEP|BookStore - Services & Controllers Architecture|UnitOfWork|BookStoreDbContext
DDEP|BookStore - Services & Controllers Architecture|UnitOfWork|GenericRepository<T>
