USE [ShoeStore];
GO

IF NOT EXISTS (SELECT 1 FROM dbo.PickupPoints)
BEGIN
    DECLARE @PickupPointID int;
    SELECT @PickupPointID = ISNULL(MAX(PickupPointID), 0) + 1 FROM dbo.PickupPoints;

    INSERT INTO dbo.PickupPoints (PickupPointID, Address)
    VALUES (@PickupPointID, N'ТЕСТОВЫЙ ПУНКТ ВЫДАЧИ — замените на фактический адрес');
END;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Customers)
BEGIN
    DECLARE @CustomerID int;
    SELECT @CustomerID = ISNULL(MAX(CustomerID), 0) + 1 FROM dbo.Customers;

    INSERT INTO dbo.Customers (CustomerID, FullName, UserID)
    VALUES (@CustomerID, N'Тестовый покупатель', NULL);
END;
GO

SELECT PickupPointID, Address FROM dbo.PickupPoints ORDER BY Address;
SELECT CustomerID, FullName FROM dbo.Customers ORDER BY FullName;
