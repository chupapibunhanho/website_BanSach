SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.Books','CoverPrice') IS NULL ALTER TABLE dbo.Books ADD CoverPrice decimal(18,2) NULL;
IF COL_LENGTH('dbo.Categories','ParentId') IS NULL ALTER TABLE dbo.Categories ADD ParentId int NULL REFERENCES dbo.Categories(CategoryId);
IF COL_LENGTH('dbo.PaymentMethods','IsActive') IS NULL ALTER TABLE dbo.PaymentMethods ADD IsActive bit NOT NULL DEFAULT 1;
IF COL_LENGTH('dbo.BookReviews','Approved') IS NULL ALTER TABLE dbo.BookReviews ADD Approved bit NOT NULL DEFAULT 0;
IF COL_LENGTH('dbo.CouponRedemptions','ReleasedAt') IS NULL ALTER TABLE dbo.CouponRedemptions ADD ReleasedAt datetime2 NULL;
IF OBJECT_ID('dbo.AuditLog') IS NULL CREATE TABLE dbo.AuditLog(
 Id bigint IDENTITY PRIMARY KEY, ActorId bigint NOT NULL, Operation nvarchar(128) NOT NULL,
 Target nvarchar(200) NULL, CreatedAtUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME());
IF OBJECT_ID('dbo.OrderDecision') IS NULL CREATE TABLE dbo.OrderDecision(
 OrderId bigint PRIMARY KEY REFERENCES dbo.Orders(OrderId), Reason nvarchar(500) NOT NULL,
 PreviousStatus varchar(20) NOT NULL, CreatedAtUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME());
IF OBJECT_ID('dbo.StockMovement') IS NULL CREATE TABLE dbo.StockMovement(
 OrderId bigint REFERENCES dbo.Orders(OrderId), BookId bigint REFERENCES dbo.Books(BookId),
 Movement varchar(10) CHECK(Movement IN ('DEBIT','RELEASE')), Quantity int NOT NULL CHECK(Quantity>0),
 PRIMARY KEY(OrderId,BookId,Movement));
IF OBJECT_ID('dbo.RefundRequest') IS NULL CREATE TABLE dbo.RefundRequest(
 PaymentId bigint PRIMARY KEY REFERENCES dbo.Payments(PaymentId), Amount decimal(18,2) NOT NULL,
 Status varchar(16) NOT NULL DEFAULT 'PENDING', CreatedAtUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME());
COMMIT;