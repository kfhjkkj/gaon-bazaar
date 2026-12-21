IF COL_LENGTH('dbo.MenuItems', 'Mrp') IS NULL
BEGIN
    ALTER TABLE dbo.MenuItems
    ADD Mrp DECIMAL(10,2) NULL;
END;
