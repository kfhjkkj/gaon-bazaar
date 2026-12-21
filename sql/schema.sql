-- Gaon Bazaar - SQL Server schema (Azure SQL compatible)
-- Run this once on an empty database.

CREATE TABLE Users (
    Id            INT IDENTITY(1,1) PRIMARY KEY,
    Phone         NVARCHAR(15)  NOT NULL UNIQUE,
    Name          NVARCHAR(100) NULL,
    Role          TINYINT       NOT NULL,          -- 1 Customer, 2 ShopOwner, 3 Rider, 4 Admin
    IsActive      BIT           NOT NULL DEFAULT 1,
    CreatedAt     DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET()
);

CREATE TABLE OtpCodes (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    Phone       NVARCHAR(15)  NOT NULL,
    CodeHash    NVARCHAR(128) NOT NULL,
    ExpiresAt   DATETIMEOFFSET NOT NULL,
    Used        BIT NOT NULL DEFAULT 0,
    Attempts    INT NOT NULL DEFAULT 0,
    CreatedAt   DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET()
);
CREATE INDEX IX_OtpCodes_Phone ON OtpCodes(Phone, CreatedAt DESC);

CREATE TABLE Shops (
    Id            INT IDENTITY(1,1) PRIMARY KEY,
    OwnerUserId   INT NOT NULL REFERENCES Users(Id),
    Name          NVARCHAR(120) NOT NULL,
    Kind          TINYINT NOT NULL,                -- 1 Restaurant, 2 Grocery, 3 Sweets
    Description   NVARCHAR(300) NULL,
    AddressText   NVARCHAR(300) NULL,
    PhotoUrl      NVARCHAR(400) NULL,
    GooglePlaceId NVARCHAR(200) NULL,
    GoogleRating  DECIMAL(3,2) NULL,
    GoogleRatingsCount INT NULL,
    GoogleMapsUrl NVARCHAR(1000) NULL,
    Latitude      DECIMAL(9,6) NULL,
    Longitude     DECIMAL(9,6) NULL,
    IsOpen        BIT NOT NULL DEFAULT 0,
    PrepMinutes   INT NOT NULL DEFAULT 15,
    CommissionPct DECIMAL(5,2) NOT NULL DEFAULT 8.00,
    IsActive      BIT NOT NULL DEFAULT 1,
    CreatedAt     DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET()
);

CREATE TABLE MenuCategories (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    ShopId    INT NOT NULL REFERENCES Shops(Id),
    Name      NVARCHAR(100) NOT NULL,
    SortOrder INT NOT NULL DEFAULT 0
);

CREATE TABLE MenuItems (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    ShopId      INT NOT NULL REFERENCES Shops(Id),
    CategoryId  INT NULL REFERENCES MenuCategories(Id),
    Brand       NVARCHAR(80) NULL,
    Category    NVARCHAR(80) NULL,
    Name        NVARCHAR(120) NOT NULL,
    Price       DECIMAL(10,2) NOT NULL,
    Mrp         DECIMAL(10,2) NULL,
    Unit        NVARCHAR(30) NULL,                 -- e.g. 1 kg, plate, packet
    PhotoUrl    NVARCHAR(400) NULL,
    IsAvailable BIT NOT NULL DEFAULT 1,            -- sold-out toggle
    IsVeg       BIT NULL,                          -- 1 veg, 0 non-veg, NULL not set
    PackUnit    TINYINT NULL,                      -- NULL normal item, 1 sold by weight (g/kg), 2 by volume (ml/L): Price is per kg or per litre
    PackSizes   NVARCHAR(100) NULL,                -- pack sizes in g or ml; supports bulk bags up to 50 kg / 50 L
    StockCount  INT NULL,                          -- for grocery, NULL = not tracked
    PriceUpdatedAt DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET(),
    CreatedAt   DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET()
);
CREATE INDEX IX_MenuItems_Shop ON MenuItems(ShopId, IsAvailable);

CREATE TABLE Orders (
    Id             BIGINT IDENTITY(1,1) PRIMARY KEY,
    CustomerId     INT NOT NULL REFERENCES Users(Id),
    ShopId         INT NOT NULL REFERENCES Shops(Id),
    OrderType      TINYINT NOT NULL,               -- 1 Pickup, 2 Delivery
    Status         TINYINT NOT NULL,               -- see OrderStatus in the API
    ItemsTotal     DECIMAL(10,2) NOT NULL,
    DeliveryFee    DECIMAL(10,2) NOT NULL DEFAULT 0,
    PlatformFee    DECIMAL(10,2) NOT NULL DEFAULT 0,
    BagFee         DECIMAL(10,2) NOT NULL DEFAULT 0,
    BagRequested   BIT NOT NULL DEFAULT 0,
    CutleryRequested BIT NOT NULL DEFAULT 0,
    CommissionPct  DECIMAL(5,2) NOT NULL DEFAULT 0,
    CommissionAmount DECIMAL(10,2) NOT NULL DEFAULT 0,
    DeliveryLatitude DECIMAL(9,6) NULL,
    DeliveryLongitude DECIMAL(9,6) NULL,
    DeliveryDistanceKm DECIMAL(8,2) NULL,
    RiderFee       DECIMAL(10,2) NOT NULL DEFAULT 0,
    GrandTotal     DECIMAL(10,2) NOT NULL,
    PaymentMethod  TINYINT NOT NULL,               -- 1 UPI, 2 Cash
    PaymentStatus  TINYINT NOT NULL DEFAULT 0,     -- 0 Pending, 1 Paid, 2 Failed
    DeliveryAddress NVARCHAR(300) NULL,
    Note           NVARCHAR(300) NULL,
    RiderId        INT NULL REFERENCES Users(Id),
    CreatedAt      DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET(),
    UpdatedAt      DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET()
);
CREATE INDEX IX_Orders_Customer ON Orders(CustomerId, CreatedAt DESC);
CREATE INDEX IX_Orders_Shop     ON Orders(ShopId, Status, CreatedAt DESC);

CREATE TABLE OrderItems (
    Id         BIGINT IDENTITY(1,1) PRIMARY KEY,
    OrderId    BIGINT NOT NULL REFERENCES Orders(Id),
    MenuItemId INT NOT NULL REFERENCES MenuItems(Id),
    Name       NVARCHAR(120) NOT NULL,             -- copied at order time
    UnitPrice  DECIMAL(10,2) NOT NULL,
    Quantity   INT NOT NULL,
    PhotoUrl   NVARCHAR(400) NULL,                 -- copied at order time for the invoice
    StockReserved BIT NOT NULL DEFAULT 0
);

CREATE TABLE OrderStatusHistory (
    Id        BIGINT IDENTITY(1,1) PRIMARY KEY,
    OrderId   BIGINT NOT NULL REFERENCES Orders(Id),
    Status    TINYINT NOT NULL,
    ChangedBy INT NULL REFERENCES Users(Id),
    ChangedAt DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET()
);

CREATE TABLE Payments (
    Id                BIGINT IDENTITY(1,1) PRIMARY KEY,
    OrderId           BIGINT NOT NULL REFERENCES Orders(Id),
    Provider          NVARCHAR(30) NOT NULL,       -- Razorpay, Cash
    ProviderOrderId   NVARCHAR(100) NULL,
    ProviderPaymentId NVARCHAR(100) NULL,
    Amount            DECIMAL(10,2) NOT NULL,
    Status            TINYINT NOT NULL,            -- 0 Created, 1 Paid, 2 Failed
    CreatedAt         DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET()
);

CREATE TABLE RevenueLedger (
    Id              BIGINT IDENTITY(1,1) PRIMARY KEY,
    OrderId         BIGINT NOT NULL REFERENCES Orders(Id),
    Category        NVARCHAR(30) NOT NULL,
    Amount          DECIMAL(10,2) NOT NULL,
    SettlementStatus NVARCHAR(20) NOT NULL DEFAULT 'Pending',
    CreatedAt       DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET(),
    SettledAt       DATETIMEOFFSET NULL
);

CREATE TABLE PlatformSettings (
    Id                INT PRIMARY KEY,
    UpiEnabled        BIT NOT NULL DEFAULT 0,
    MerchantVpa       NVARCHAR(100) NOT NULL DEFAULT '',
    MerchantName      NVARCHAR(120) NOT NULL DEFAULT 'Gaon Bazaar',
    PlatformFee       DECIMAL(10,2) NOT NULL DEFAULT 5,
    BagFee            DECIMAL(10,2) NOT NULL DEFAULT 5,
    FoodCommissionPct DECIMAL(5,2) NOT NULL DEFAULT 10
);

CREATE TABLE DeviceTokens (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    UserId    INT NOT NULL REFERENCES Users(Id),
    Token     NVARCHAR(400) NOT NULL,
    CreatedAt DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET()
);
CREATE UNIQUE INDEX UX_DeviceTokens_Token ON DeviceTokens(Token);

CREATE TABLE RestaurantApplications (
    Id            INT IDENTITY(1,1) PRIMARY KEY,
    OwnerUserId   INT NOT NULL REFERENCES Users(Id),
    Name          NVARCHAR(120) NOT NULL,
    Description   NVARCHAR(300) NULL,
    AddressText   NVARCHAR(300) NULL,
    Latitude      DECIMAL(9,6) NULL,
    Longitude     DECIMAL(9,6) NULL,
    PhotoUrl      NVARCHAR(400) NULL,
    GooglePlaceId NVARCHAR(200) NULL,
    Status        TINYINT NOT NULL DEFAULT 1,       -- 1 Pending, 2 Approved, 3 Rejected
    ReviewNote    NVARCHAR(1000) NULL,
    ReviewedBy    INT NULL REFERENCES Users(Id),
    SubmittedAt   DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET(),
    ReviewedAt    DATETIMEOFFSET NULL,
    ShopId        INT NULL REFERENCES Shops(Id)
);
CREATE INDEX IX_RestaurantApplications_Status_SubmittedAt
    ON RestaurantApplications(Status, SubmittedAt);

CREATE TABLE RiderLocations (
    RiderId    INT PRIMARY KEY REFERENCES Users(Id),
    Latitude   DECIMAL(9,6) NOT NULL,
    Longitude  DECIMAL(9,6) NOT NULL,
    IsOnline   BIT NOT NULL DEFAULT 0,
    UpdatedAt  DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET()
);

CREATE TABLE RiderFeedback (
    Id         BIGINT IDENTITY(1,1) PRIMARY KEY,
    OrderId    BIGINT NOT NULL REFERENCES Orders(Id),
    CustomerId INT NOT NULL REFERENCES Users(Id),
    RiderId    INT NOT NULL REFERENCES Users(Id),
    Rating     TINYINT NOT NULL,
    Comment    NVARCHAR(1000) NULL,
    CreatedAt  DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET()
);
CREATE UNIQUE INDEX UX_RiderFeedback_OrderId ON RiderFeedback(OrderId);
CREATE INDEX IX_RiderFeedback_RiderId_CreatedAt ON RiderFeedback(RiderId, CreatedAt DESC);

CREATE TABLE RiderDeliveryOffers (
    Id          BIGINT IDENTITY(1,1) PRIMARY KEY,
    OrderId     BIGINT NOT NULL REFERENCES Orders(Id),
    RiderId     INT NOT NULL REFERENCES Users(Id),
    Status      TINYINT NOT NULL DEFAULT 1,         -- 1 Pending, 2 Accepted, 3 Rejected
    OfferedAt   DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET(),
    RespondedAt DATETIMEOFFSET NULL
);
CREATE UNIQUE INDEX UX_RiderDeliveryOffers_OrderId_RiderId
    ON RiderDeliveryOffers(OrderId, RiderId);

CREATE TABLE RiderPayoutRequests (
    Id          BIGINT IDENTITY(1,1) PRIMARY KEY,
    RiderId     INT NOT NULL REFERENCES Users(Id),
    Amount      DECIMAL(10,2) NOT NULL,
    UpiId       NVARCHAR(100) NOT NULL,
    Status      TINYINT NOT NULL DEFAULT 1,         -- 1 Pending, 2 Paid, 3 Rejected
    AdminNote   NVARCHAR(1000) NULL,
    ReviewedBy  INT NULL REFERENCES Users(Id),
    RequestedAt DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET(),
    ReviewedAt  DATETIMEOFFSET NULL
);
CREATE INDEX IX_RiderPayoutRequests_RiderId_Status
    ON RiderPayoutRequests(RiderId, Status);

-- Sample data for testing (replace with your real shops)
-- Create your admin login first (Role 4 = Admin), then log in with this phone via OTP:
-- INSERT INTO Users (Phone, Name, Role) VALUES ('[ADMIN PHONE]', 'Admin', 4);
-- To make someone a delivery rider: they log in once with OTP, then run:
--   UPDATE Users SET Role = 3 WHERE Phone = '[RIDER PHONE]';
