IF COL_LENGTH('dbo.MenuItems', 'Brand') IS NULL
BEGIN
    ALTER TABLE dbo.MenuItems
    ADD Brand NVARCHAR(80) NULL;
END;

IF COL_LENGTH('dbo.MenuItems', 'Category') IS NULL
BEGIN
    ALTER TABLE dbo.MenuItems
    ADD Category NVARCHAR(80) NULL;
END;
