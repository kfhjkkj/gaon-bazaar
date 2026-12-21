IF COL_LENGTH('dbo.Orders', 'PlatformFee') IS NULL
BEGIN
    ALTER TABLE dbo.Orders
    ADD PlatformFee DECIMAL(10,2) NOT NULL
        CONSTRAINT DF_Orders_PlatformFee DEFAULT (0);
END;
