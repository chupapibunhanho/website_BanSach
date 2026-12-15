SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.Books','CoverPrice') IS NULL ALTER TABLE dbo.Books ADD CoverPrice decimal(18,2) NULL;
IF COL_LENGTH('dbo.PaymentMethods','IsActive') IS NULL ALTER TABLE dbo.PaymentMethods ADD IsActive bit NOT NULL CONSTRAINT DF_PaymentMethods_IsActive DEFAULT 1;
IF COL_LENGTH('dbo.BookReviews','Approved') IS NULL ALTER TABLE dbo.BookReviews ADD Approved bit NOT NULL DEFAULT 0;
IF COL_LENGTH('dbo.CouponRedemptions','ReleasedAt') IS NULL ALTER TABLE dbo.CouponRedemptions ADD ReleasedAt datetime2 NULL;
COMMIT;
