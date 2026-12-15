-- Bookstore | 15/12/2026 | DDL đối chiếu từ sys.* trên SQL Server
-- Chỉ dùng để đối chiếu hoặc dựng trong database trống riêng biệt.
-- Không USE, không CREATE DATABASE, không DROP, không sao chép dữ liệu hoặc quyền.
-- Schema dbo có sẵn. Collation nguồn SQL_Latin1_General_CP1_CI_AS.
-- 18 bảng, 130 cột (16 IDENTITY, 2 computed persisted), 36 DEFAULT.
-- 18 PK, 12 UNIQUE, 22 CHECK, 22 FK, 13 index độc lập. 2 trigger, 0 procedure người dùng.
-- Bản dựng mới, chưa bao gồm danh mục cha.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

-- 1. Bảng và DEFAULT
CREATE TABLE [dbo].[Addresses] (
    [AddressId] bigint IDENTITY(1,1) NOT NULL,
    [UserId] bigint NOT NULL,
    [RecipientName] nvarchar(128) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [PhoneNumber] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [AddressLine1] nvarchar(255) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [City] nvarchar(100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [PostalCode] nvarchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [IsDefault] bit NOT NULL CONSTRAINT [DF_Addresses_IsDefault] DEFAULT ((0)),
    [IsDeleted] bit NOT NULL CONSTRAINT [DF_Addresses_IsDeleted] DEFAULT ((0)),
    [UpdatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Addresses_UpdatedAt] DEFAULT (sysutcdatetime()),
    [DeletedAtUtc] datetime2(3) NULL,
    [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Addresses_CreatedAt] DEFAULT (sysutcdatetime())
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[Authors] (
    [AuthorId] int IDENTITY(1,1) NOT NULL,
    [AuthorName] nvarchar(150) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [IsDeleted] bit NOT NULL CONSTRAINT [DF_Authors_IsDeleted] DEFAULT ((0)),
    [UpdatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Authors_UpdatedAt] DEFAULT (sysutcdatetime()),
    [DeletedAtUtc] datetime2(3) NULL
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[BookAuthors] (
    [BookId] bigint NOT NULL,
    [AuthorId] int NOT NULL
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[BookReviews] (
    [ReviewId] bigint IDENTITY(1,1) NOT NULL,
    [BookId] bigint NOT NULL,
    [UserId] bigint NOT NULL,
    [Rating] tinyint NOT NULL,
    [Title] nvarchar(150) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Comment] nvarchar(1000) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_BookReviews_CreatedAt] DEFAULT (sysutcdatetime()),
    [UpdatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_BookReviews_UpdatedAt] DEFAULT (sysutcdatetime()),
    [IsDeleted] bit NOT NULL CONSTRAINT [DF_BookReviews_IsDeleted] DEFAULT ((0)),
    [DeletedAtUtc] datetime2(3) NULL,
    [Approved] bit NOT NULL CONSTRAINT [DF__BookRevie__Appro__4D5F7D71] DEFAULT ((0))
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[Books] (
    [BookId] bigint IDENTITY(1,1) NOT NULL,
    [ISBN13] char(13) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [Title] nvarchar(256) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [CategoryId] int NULL,
    [PublisherId] int NULL,
    [Price] decimal(12,2) NOT NULL,
    [Stock] int NOT NULL CONSTRAINT [DF_Books_Stock] DEFAULT ((0)),
    [CoverUrl] nvarchar(512) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Description] nvarchar(max) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [Active] bit NOT NULL CONSTRAINT [DF_Books_Active] DEFAULT ((1)),
    [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Books_CreatedAt] DEFAULT (sysutcdatetime()),
    [UpdatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Books_UpdatedAt] DEFAULT (sysutcdatetime()),
    [IsDeleted] bit NOT NULL CONSTRAINT [DF_Books_IsDeleted] DEFAULT ((0)),
    [DeletedAtUtc] datetime2(3) NULL,
    [CoverPrice] decimal(18,2) NULL
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY];
GO

CREATE TABLE [dbo].[CartItems] (
    [CartItemId] bigint IDENTITY(1,1) NOT NULL,
    [CartId] bigint NOT NULL,
    [BookId] bigint NOT NULL,
    [Quantity] int NOT NULL
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[Categories] (
    [CategoryId] int IDENTITY(1,1) NOT NULL,
    [CategoryCode] nvarchar(30) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [Name] nvarchar(128) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [IsDeleted] bit NOT NULL CONSTRAINT [DF_Categories_IsDeleted] DEFAULT ((0)),
    [UpdatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Categories_UpdatedAt] DEFAULT (sysutcdatetime()),
    [DeletedAtUtc] datetime2(3) NULL
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[CouponRedemptions] (
    [ReleasedAt] datetime2 NULL,
    [RedemptionId] bigint IDENTITY(1,1) NOT NULL,
    [CouponId] bigint NOT NULL,
    [OrderId] bigint NOT NULL,
    [UserId] bigint NOT NULL,
    [AmountApplied] decimal(12,2) NOT NULL,
    [RedeemedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_CouponRedemptions_RedeemedAt] DEFAULT (sysutcdatetime())
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[Coupons] (
    [CouponId] bigint IDENTITY(1,1) NOT NULL,
    [Code] varchar(30) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [Type] varchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [Value] decimal(12,2) NOT NULL,
    [IsActive] bit NOT NULL CONSTRAINT [DF_Coupons_IsActive] DEFAULT ((1)),
    [MaxUses] int NULL,
    [UsedCount] int NOT NULL CONSTRAINT [DF_Coupons_UsedCount] DEFAULT ((0)),
    [RemainingCount] AS (case when [MaxUses] IS NULL then NULL else [MaxUses]-[UsedCount] end) PERSISTED,
    [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Coupons_CreatedAt] DEFAULT (sysutcdatetime())
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[Favorites] (
    [UserId] bigint NOT NULL,
    [BookId] bigint NOT NULL,
    [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Favorites_CreatedAt] DEFAULT (sysutcdatetime())
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[OrderItems] (
    [OrderItemId] bigint IDENTITY(1,1) NOT NULL,
    [OrderId] bigint NOT NULL,
    [BookId] bigint NOT NULL,
    [Quantity] int NOT NULL,
    [UnitPrice] decimal(12,2) NOT NULL
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[Orders] (
    [OrderId] bigint IDENTITY(1,1) NOT NULL,
    [OrderCode] varchar(32) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [UserId] bigint NULL,
    [BuyerName] nvarchar(128) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [BuyerEmail] varchar(255) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [BuyerPhone] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [ShipAddress] nvarchar(512) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [StatusCode] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL CONSTRAINT [DF_Orders_Status] DEFAULT ('PENDING'),
    [PaymentStatusCode] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL CONSTRAINT [DF_Orders_PaymentStatus] DEFAULT ('UNPAID'),
    [PaymentMethodId] int NULL,
    [Subtotal] decimal(12,2) NOT NULL,
    [DiscountTotal] decimal(12,2) NOT NULL CONSTRAINT [DF_Orders_Discount] DEFAULT ((0)),
    [ShippingFee] decimal(12,2) NOT NULL CONSTRAINT [DF_Orders_Shipping] DEFAULT ((0)),
    [GrandTotal] AS (([Subtotal]-[DiscountTotal])+[ShippingFee]) PERSISTED,
    [CarrierName] nvarchar(100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [TrackingNumber] varchar(100) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [ShipmentStatusCode] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [ShippedAtUtc] datetime2(3) NULL,
    [DeliveredAtUtc] datetime2(3) NULL,
    [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Orders_CreatedAt] DEFAULT (sysutcdatetime()),
    [CompletedAtUtc] datetime2(3) NULL
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[PaymentMethods] (
    [IsActive] bit NOT NULL CONSTRAINT [DF_PaymentMethods_IsActive] DEFAULT ((1)),
    [MethodId] int IDENTITY(1,1) NOT NULL,
    [MethodCode] varchar(32) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [MethodName] nvarchar(100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[Payments] (
    [PaymentId] bigint IDENTITY(1,1) NOT NULL,
    [OrderId] bigint NOT NULL,
    [PaymentMethodId] int NULL,
    [PaymentCode] varchar(40) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [Amount] decimal(12,2) NOT NULL,
    [Currency] char(3) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL CONSTRAINT [DF_Payments_Currency] DEFAULT ('VND'),
    [StatusCode] varchar(20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL CONSTRAINT [DF_Payments_Status] DEFAULT ('PENDING'),
    [PaidAtUtc] datetime2(3) NULL,
    [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Payments_CreatedAt] DEFAULT (sysutcdatetime())
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[Publishers] (
    [PublisherId] int IDENTITY(1,1) NOT NULL,
    [PublisherName] nvarchar(200) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [IsDeleted] bit NOT NULL CONSTRAINT [DF_Publishers_IsDeleted] DEFAULT ((0)),
    [UpdatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Publishers_UpdatedAt] DEFAULT (sysutcdatetime()),
    [DeletedAtUtc] datetime2(3) NULL
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[Roles] (
    [RoleId] int IDENTITY(1,1) NOT NULL,
    [RoleName] nvarchar(50) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[ShoppingCarts] (
    [CartId] bigint IDENTITY(1,1) NOT NULL,
    [UserId] bigint NOT NULL,
    [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_ShoppingCarts_CreatedAt] DEFAULT (sysutcdatetime())
) ON [PRIMARY];
GO

CREATE TABLE [dbo].[Users] (
    [UserId] bigint IDENTITY(1,1) NOT NULL,
    [Email] varchar(255) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [Password] nvarchar(255) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
    [FullName] nvarchar(128) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    [RoleId] int NOT NULL,
    [IsActive] bit NOT NULL CONSTRAINT [DF_Users_IsActive] DEFAULT ((1)),
    [CreatedAtUtc] datetime2(3) NOT NULL CONSTRAINT [DF_Users_CreatedAt] DEFAULT (sysutcdatetime())
) ON [PRIMARY];
GO

-- 2. Khóa chính và ràng buộc duy nhất
ALTER TABLE [dbo].[Addresses] ADD CONSTRAINT [PK_Addresses] PRIMARY KEY CLUSTERED ([AddressId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Authors] ADD CONSTRAINT [PK_Authors] PRIMARY KEY CLUSTERED ([AuthorId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[BookAuthors] ADD CONSTRAINT [PK_BookAuthors] PRIMARY KEY CLUSTERED ([BookId] ASC, [AuthorId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[BookReviews] ADD CONSTRAINT [PK_BookReviews] PRIMARY KEY CLUSTERED ([ReviewId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Books] ADD CONSTRAINT [PK_Books] PRIMARY KEY CLUSTERED ([BookId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Books] ADD CONSTRAINT [UQ_Books_ISBN] UNIQUE NONCLUSTERED ([ISBN13] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[CartItems] ADD CONSTRAINT [PK_CartItems] PRIMARY KEY CLUSTERED ([CartItemId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[CartItems] ADD CONSTRAINT [UQ_CartItems] UNIQUE NONCLUSTERED ([CartId] ASC, [BookId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Categories] ADD CONSTRAINT [PK_Categories] PRIMARY KEY CLUSTERED ([CategoryId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Categories] ADD CONSTRAINT [UQ_Categories_Code] UNIQUE NONCLUSTERED ([CategoryCode] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[CouponRedemptions] ADD CONSTRAINT [PK_CouponRedemptions] PRIMARY KEY CLUSTERED ([RedemptionId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[CouponRedemptions] ADD CONSTRAINT [UQ_CouponRedemptions_UserCoupon] UNIQUE NONCLUSTERED ([CouponId] ASC, [UserId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[CouponRedemptions] ADD CONSTRAINT [UQ_CouponRedemptions_Order] UNIQUE NONCLUSTERED ([OrderId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Coupons] ADD CONSTRAINT [PK_Coupons] PRIMARY KEY CLUSTERED ([CouponId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Coupons] ADD CONSTRAINT [UQ_Coupons_Code] UNIQUE NONCLUSTERED ([Code] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Favorites] ADD CONSTRAINT [PK_Favorites] PRIMARY KEY CLUSTERED ([UserId] ASC, [BookId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[OrderItems] ADD CONSTRAINT [PK_OrderItems] PRIMARY KEY CLUSTERED ([OrderItemId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Orders] ADD CONSTRAINT [PK_Orders] PRIMARY KEY CLUSTERED ([OrderId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Orders] ADD CONSTRAINT [UQ_Orders_Code] UNIQUE NONCLUSTERED ([OrderCode] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[PaymentMethods] ADD CONSTRAINT [PK_PaymentMethods] PRIMARY KEY CLUSTERED ([MethodId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[PaymentMethods] ADD CONSTRAINT [UQ_PaymentMethods_Code] UNIQUE NONCLUSTERED ([MethodCode] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Payments] ADD CONSTRAINT [PK_Payments] PRIMARY KEY CLUSTERED ([PaymentId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Payments] ADD CONSTRAINT [UQ_Payments_Code] UNIQUE NONCLUSTERED ([PaymentCode] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Publishers] ADD CONSTRAINT [PK_Publishers] PRIMARY KEY CLUSTERED ([PublisherId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Publishers] ADD CONSTRAINT [UQ_Publishers_Name] UNIQUE NONCLUSTERED ([PublisherName] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Roles] ADD CONSTRAINT [PK_Roles] PRIMARY KEY CLUSTERED ([RoleId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Roles] ADD CONSTRAINT [UQ_Roles_RoleName] UNIQUE NONCLUSTERED ([RoleName] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[ShoppingCarts] ADD CONSTRAINT [PK_ShoppingCarts] PRIMARY KEY CLUSTERED ([CartId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Users] ADD CONSTRAINT [PK_Users] PRIMARY KEY CLUSTERED ([UserId] ASC) ON [PRIMARY];
ALTER TABLE [dbo].[Users] ADD CONSTRAINT [UQ_Users_Email] UNIQUE NONCLUSTERED ([Email] ASC) ON [PRIMARY];
GO

-- 3. Chỉ mục độc lập
CREATE UNIQUE NONCLUSTERED INDEX [IX_Addresses_DefaultPerUser] ON [dbo].[Addresses] ([UserId] ASC)
    WHERE ([IsDefault]=(1) AND [IsDeleted]=(0)) ON [PRIMARY];

CREATE UNIQUE NONCLUSTERED INDEX [IX_BookReviews_BookUser_Active] ON [dbo].[BookReviews] ([BookId] ASC, [UserId] ASC)
    WHERE ([IsDeleted]=(0)) ON [PRIMARY];

CREATE NONCLUSTERED INDEX [IX_CouponRedemptions_Coupon_RedeemedAt] ON [dbo].[CouponRedemptions] ([CouponId] ASC, [RedeemedAtUtc] DESC) ON [PRIMARY];

CREATE NONCLUSTERED INDEX [IX_OrderItems_Order] ON [dbo].[OrderItems] ([OrderId] ASC) ON [PRIMARY];

CREATE NONCLUSTERED INDEX [IX_Orders_Created] ON [dbo].[Orders] ([CreatedAtUtc] DESC) ON [PRIMARY];

CREATE NONCLUSTERED INDEX [IX_Orders_User_Created] ON [dbo].[Orders] ([UserId] ASC, [CreatedAtUtc] DESC)
    WHERE ([UserId] IS NOT NULL) ON [PRIMARY];

CREATE NONCLUSTERED INDEX [IX_Orders_Status_Created] ON [dbo].[Orders] ([StatusCode] ASC, [CreatedAtUtc] DESC) ON [PRIMARY];

CREATE NONCLUSTERED INDEX [IX_Orders_PaymentStatus_Created] ON [dbo].[Orders] ([PaymentStatusCode] ASC, [CreatedAtUtc] DESC) ON [PRIMARY];

CREATE NONCLUSTERED INDEX [IX_Orders_PaymentMethod] ON [dbo].[Orders] ([PaymentMethodId] ASC)
    WHERE ([PaymentMethodId] IS NOT NULL) ON [PRIMARY];

CREATE UNIQUE NONCLUSTERED INDEX [IX_Orders_Tracking] ON [dbo].[Orders] ([TrackingNumber] ASC)
    WHERE ([TrackingNumber] IS NOT NULL) ON [PRIMARY];

CREATE NONCLUSTERED INDEX [IX_Payments_Order] ON [dbo].[Payments] ([OrderId] ASC, [CreatedAtUtc] DESC) ON [PRIMARY];

CREATE NONCLUSTERED INDEX [IX_Payments_Status_Created] ON [dbo].[Payments] ([StatusCode] ASC, [CreatedAtUtc] DESC) ON [PRIMARY];

CREATE UNIQUE NONCLUSTERED INDEX [IX_ShoppingCarts_User] ON [dbo].[ShoppingCarts] ([UserId] ASC) ON [PRIMARY];
GO

-- 4. CHECK
ALTER TABLE [dbo].[BookReviews] WITH CHECK ADD CONSTRAINT [CK_BookReviews_Rating] CHECK ([Rating]>=(1) AND [Rating]<=(5));
ALTER TABLE [dbo].[Books] WITH CHECK ADD CONSTRAINT [CK_Books_Price] CHECK ([Price]>=(0));
ALTER TABLE [dbo].[Books] WITH CHECK ADD CONSTRAINT [CK_Books_Stock] CHECK ([Stock]>=(0));
ALTER TABLE [dbo].[CartItems] WITH CHECK ADD CONSTRAINT [CK_CartItems_Quantity] CHECK ([Quantity]>(0));
ALTER TABLE [dbo].[CouponRedemptions] WITH CHECK ADD CONSTRAINT [CK_CouponRedemptions_Amount] CHECK ([AmountApplied]>=(0));
ALTER TABLE [dbo].[Coupons] WITH CHECK ADD CONSTRAINT [CK_Coupons_Type] CHECK ([Type]='PERCENT' OR [Type]='AMOUNT');
ALTER TABLE [dbo].[Coupons] WITH CHECK ADD CONSTRAINT [CK_Coupons_Usage] CHECK ([MaxUses] IS NULL OR [MaxUses]>=(0) AND ([UsedCount]>=(0) AND [UsedCount]<=[MaxUses]));
ALTER TABLE [dbo].[Coupons] WITH CHECK ADD CONSTRAINT [CK_Coupons_Value] CHECK ([Type]='PERCENT' AND [Value]>(0) AND [Value]<=(100) OR [Type]='AMOUNT' AND [Value]>(0));
ALTER TABLE [dbo].[OrderItems] WITH CHECK ADD CONSTRAINT [CK_OrderItems_Price] CHECK ([UnitPrice]>=(0));
ALTER TABLE [dbo].[OrderItems] WITH CHECK ADD CONSTRAINT [CK_OrderItems_Quantity] CHECK ([Quantity]>(0));
ALTER TABLE [dbo].[Orders] WITH CHECK ADD CONSTRAINT [CK_Orders_CompletedAt] CHECK ([CompletedAtUtc] IS NULL OR [StatusCode]='COMPLETED');
ALTER TABLE [dbo].[Orders] WITH CHECK ADD CONSTRAINT [CK_Orders_DeliveredAt] CHECK ([DeliveredAtUtc] IS NULL OR [ShipmentStatusCode]='DELIVERED');
ALTER TABLE [dbo].[Orders] WITH CHECK ADD CONSTRAINT [CK_Orders_Discount] CHECK ([DiscountTotal]>=(0) AND [DiscountTotal]<=[Subtotal]);
ALTER TABLE [dbo].[Orders] WITH CHECK ADD CONSTRAINT [CK_Orders_GrandTotal] CHECK ((([Subtotal]-[DiscountTotal])+[ShippingFee])>=(0));
ALTER TABLE [dbo].[Orders] WITH CHECK ADD CONSTRAINT [CK_Orders_PaymentStatus] CHECK ([PaymentStatusCode]='REFUNDED' OR [PaymentStatusCode]='FAILED' OR [PaymentStatusCode]='PAID' OR [PaymentStatusCode]='PENDING' OR [PaymentStatusCode]='UNPAID');
ALTER TABLE [dbo].[Orders] WITH CHECK ADD CONSTRAINT [CK_Orders_ShipmentStatus] CHECK ([ShipmentStatusCode] IS NULL OR ([ShipmentStatusCode]='FAILED' OR [ShipmentStatusCode]='DELIVERED' OR [ShipmentStatusCode]='IN_TRANSIT' OR [ShipmentStatusCode]='PENDING' OR [ShipmentStatusCode]='NOT_REQUIRED'));
ALTER TABLE [dbo].[Orders] WITH CHECK ADD CONSTRAINT [CK_Orders_ShippedAt] CHECK ([ShippedAtUtc] IS NULL OR ([ShipmentStatusCode]='FAILED' OR [ShipmentStatusCode]='DELIVERED' OR [ShipmentStatusCode]='IN_TRANSIT'));
ALTER TABLE [dbo].[Orders] WITH CHECK ADD CONSTRAINT [CK_Orders_Shipping] CHECK ([ShippingFee]>=(0));
ALTER TABLE [dbo].[Orders] WITH CHECK ADD CONSTRAINT [CK_Orders_StatusCode] CHECK ([StatusCode]='RETURNED' OR [StatusCode]='CANCELLED' OR [StatusCode]='COMPLETED' OR [StatusCode]='SHIPPING' OR [StatusCode]='PROCESSING' OR [StatusCode]='CONFIRMED' OR [StatusCode]='PENDING');
ALTER TABLE [dbo].[Orders] WITH CHECK ADD CONSTRAINT [CK_Orders_Subtotal] CHECK ([Subtotal]>=(0));
ALTER TABLE [dbo].[Payments] WITH CHECK ADD CONSTRAINT [CK_Payments_Amount] CHECK ([Amount]>(0));
ALTER TABLE [dbo].[Payments] WITH CHECK ADD CONSTRAINT [CK_Payments_Status] CHECK ([StatusCode]='REFUNDED' OR [StatusCode]='FAILED' OR [StatusCode]='PAID' OR [StatusCode]='PENDING');
GO

-- 5. Khóa ngoại
ALTER TABLE [dbo].[Addresses] WITH CHECK ADD CONSTRAINT [FK_Addresses_User] FOREIGN KEY ([UserId])
    REFERENCES [dbo].[Users] ([UserId]) ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE [dbo].[BookAuthors] WITH CHECK ADD CONSTRAINT [FK_BookAuthors_Author] FOREIGN KEY ([AuthorId])
    REFERENCES [dbo].[Authors] ([AuthorId]) ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE [dbo].[BookAuthors] WITH CHECK ADD CONSTRAINT [FK_BookAuthors_Book] FOREIGN KEY ([BookId])
    REFERENCES [dbo].[Books] ([BookId]) ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE [dbo].[BookReviews] WITH CHECK ADD CONSTRAINT [FK_BookReviews_Book] FOREIGN KEY ([BookId])
    REFERENCES [dbo].[Books] ([BookId]) ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE [dbo].[BookReviews] WITH CHECK ADD CONSTRAINT [FK_BookReviews_User] FOREIGN KEY ([UserId])
    REFERENCES [dbo].[Users] ([UserId]) ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Books] WITH CHECK ADD CONSTRAINT [FK_Books_Category] FOREIGN KEY ([CategoryId])
    REFERENCES [dbo].[Categories] ([CategoryId]) ON DELETE SET NULL ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Books] WITH CHECK ADD CONSTRAINT [FK_Books_Publisher] FOREIGN KEY ([PublisherId])
    REFERENCES [dbo].[Publishers] ([PublisherId]) ON DELETE SET NULL ON UPDATE NO ACTION;

ALTER TABLE [dbo].[CartItems] WITH CHECK ADD CONSTRAINT [FK_CartItems_Book] FOREIGN KEY ([BookId])
    REFERENCES [dbo].[Books] ([BookId]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[CartItems] WITH CHECK ADD CONSTRAINT [FK_CartItems_Cart] FOREIGN KEY ([CartId])
    REFERENCES [dbo].[ShoppingCarts] ([CartId]) ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE [dbo].[CouponRedemptions] WITH CHECK ADD CONSTRAINT [FK_CouponRedemptions_Coupon] FOREIGN KEY ([CouponId])
    REFERENCES [dbo].[Coupons] ([CouponId]) ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE [dbo].[CouponRedemptions] WITH CHECK ADD CONSTRAINT [FK_CouponRedemptions_Order] FOREIGN KEY ([OrderId])
    REFERENCES [dbo].[Orders] ([OrderId]) ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE [dbo].[CouponRedemptions] WITH CHECK ADD CONSTRAINT [FK_CouponRedemptions_User] FOREIGN KEY ([UserId])
    REFERENCES [dbo].[Users] ([UserId]) ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Favorites] WITH CHECK ADD CONSTRAINT [FK_Favorites_Book] FOREIGN KEY ([BookId])
    REFERENCES [dbo].[Books] ([BookId]) ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Favorites] WITH CHECK ADD CONSTRAINT [FK_Favorites_User] FOREIGN KEY ([UserId])
    REFERENCES [dbo].[Users] ([UserId]) ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE [dbo].[OrderItems] WITH CHECK ADD CONSTRAINT [FK_OrderItems_Book] FOREIGN KEY ([BookId])
    REFERENCES [dbo].[Books] ([BookId]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[OrderItems] WITH CHECK ADD CONSTRAINT [FK_OrderItems_Order] FOREIGN KEY ([OrderId])
    REFERENCES [dbo].[Orders] ([OrderId]) ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Orders] WITH CHECK ADD CONSTRAINT [FK_Orders_PaymentMethod] FOREIGN KEY ([PaymentMethodId])
    REFERENCES [dbo].[PaymentMethods] ([MethodId]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Orders] WITH CHECK ADD CONSTRAINT [FK_Orders_User] FOREIGN KEY ([UserId])
    REFERENCES [dbo].[Users] ([UserId]) ON DELETE SET NULL ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Payments] WITH CHECK ADD CONSTRAINT [FK_Payments_Method] FOREIGN KEY ([PaymentMethodId])
    REFERENCES [dbo].[PaymentMethods] ([MethodId]) ON DELETE NO ACTION ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Payments] WITH CHECK ADD CONSTRAINT [FK_Payments_Order] FOREIGN KEY ([OrderId])
    REFERENCES [dbo].[Orders] ([OrderId]) ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE [dbo].[ShoppingCarts] WITH CHECK ADD CONSTRAINT [FK_ShoppingCarts_User] FOREIGN KEY ([UserId])
    REFERENCES [dbo].[Users] ([UserId]) ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE [dbo].[Users] WITH CHECK ADD CONSTRAINT [FK_Users_Role] FOREIGN KEY ([RoleId])
    REFERENCES [dbo].[Roles] ([RoleId]) ON DELETE NO ACTION ON UPDATE NO ACTION;
GO

-- 6. Trigger từ sys.sql_modules, giữ trạng thái và tùy chọn phiên khi tạo
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* Trigger enforce: coupon active + quota + đúng user của order + update UsedCount (an toàn concurrency) */
CREATE   TRIGGER dbo.TR_CouponRedemptions_EnforceRules
ON dbo.CouponRedemptions
AFTER INSERT, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    /* INSERT */
    IF EXISTS (SELECT 1 FROM inserted)
    BEGIN
        -- Coupon phải active
        IF EXISTS (
            SELECT 1
            FROM inserted i
            JOIN dbo.Coupons c ON c.CouponId = i.CouponId
            WHERE c.IsActive = 0
        )
        BEGIN
            RAISERROR(N'Mã giảm giá hiện không còn hiệu lực.', 16, 1);
            ROLLBACK TRANSACTION;
            RETURN;
        END

        -- Coupon chỉ áp dụng cho order có UserId và đúng user
        IF EXISTS (
            SELECT 1
            FROM inserted i
            JOIN dbo.Orders o ON o.OrderId = i.OrderId
            WHERE o.UserId IS NULL OR o.UserId <> i.UserId
        )
        BEGIN
            RAISERROR(N'Coupon chỉ áp dụng cho đơn hàng có UserId và phải đúng người đặt.', 16, 1);
            ROLLBACK TRANSACTION;
            RETURN;
        END

        -- Quota: tăng UsedCount nếu không vượt MaxUses (an toàn concurrency)
        ;WITH x AS (
            SELECT CouponId, Cnt = COUNT(*)
            FROM inserted
            GROUP BY CouponId
        )
        UPDATE c
            SET c.UsedCount = c.UsedCount + x.Cnt
        FROM dbo.Coupons c WITH (UPDLOCK, HOLDLOCK)
        JOIN x ON x.CouponId = c.CouponId
        WHERE c.MaxUses IS NULL OR (c.UsedCount + x.Cnt) <= c.MaxUses;

        -- Nếu có coupon mà UsedCount vượt quota => rollback
        IF EXISTS (
            SELECT 1
            FROM inserted i
            JOIN dbo.Coupons c ON c.CouponId = i.CouponId
            WHERE c.MaxUses IS NOT NULL AND c.UsedCount > c.MaxUses
        )
        BEGIN
            RAISERROR(N'Mã giảm giá đã hết lượt sử dụng.', 16, 1);
            ROLLBACK TRANSACTION;
            RETURN;
        END
    END

    /* DELETE (tuỳ nghiệp vụ): nếu xoá redemption thì trừ UsedCount */
    IF EXISTS (SELECT 1 FROM deleted)
    BEGIN
        ;WITH x AS (
            SELECT CouponId, Cnt = COUNT(*)
            FROM deleted
            GROUP BY CouponId
        )
        UPDATE c
            SET c.UsedCount = CASE WHEN c.UsedCount >= x.Cnt THEN c.UsedCount - x.Cnt ELSE 0 END
        FROM dbo.Coupons c WITH (UPDLOCK, HOLDLOCK)
        JOIN x ON x.CouponId = c.CouponId;
    END
END

GO
ENABLE TRIGGER [dbo].[TR_CouponRedemptions_EnforceRules] ON [dbo].[CouponRedemptions];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO




CREATE   TRIGGER dbo.TR_OrderItems_CheckStock
ON dbo.OrderItems
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @HasError BIT = 0;

    ;WITH d AS (
        SELECT BookId, Qty = SUM(Quantity)
        FROM deleted
        GROUP BY BookId
    ),
    i AS (
        SELECT BookId, Qty = SUM(Quantity)
        FROM inserted
        GROUP BY BookId
    ),
    x AS (
        SELECT
            BookId = COALESCE(i.BookId, d.BookId),
            DeltaQty = ISNULL(i.Qty,0) - ISNULL(d.Qty,0)
        FROM i
        FULL JOIN d ON d.BookId = i.BookId
    )
    SELECT @HasError = 1
    FROM x
    JOIN dbo.Books b ON b.BookId = x.BookId
    WHERE x.DeltaQty > 0
      AND (b.IsDeleted = 1 OR b.Active = 0 OR b.Stock < x.DeltaQty);

    IF (@HasError = 1)
    BEGIN
        RAISERROR(N'Không đủ tồn kho hoặc sách không còn bán.', 16, 1);
        ROLLBACK TRANSACTION;
        RETURN;
    END

    -- Trừ kho
    ;WITH d AS (
        SELECT BookId, Qty = SUM(Quantity)
        FROM deleted
        GROUP BY BookId
    ),
    i AS (
        SELECT BookId, Qty = SUM(Quantity)
        FROM inserted
        GROUP BY BookId
    ),
    x AS (
        SELECT
            BookId = COALESCE(i.BookId, d.BookId),
            DeltaQty = ISNULL(i.Qty,0) - ISNULL(d.Qty,0)
        FROM i
        FULL JOIN d ON d.BookId = i.BookId
    )
    UPDATE b
       SET b.Stock = b.Stock - x.DeltaQty,
           b.UpdatedAtUtc = SYSUTCDATETIME()
    FROM dbo.Books b WITH (UPDLOCK, HOLDLOCK)
    JOIN x ON x.BookId = b.BookId
    WHERE x.DeltaQty > 0;
END

GO
ENABLE TRIGGER [dbo].[TR_OrderItems_CheckStock] ON [dbo].[OrderItems];
GO

-- 7. Không tìm thấy stored procedure người dùng trong snapshot này.
