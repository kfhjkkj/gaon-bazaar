ALTER TABLE Shops ADD
    PhotoUrl NVARCHAR(400) NULL,
    GooglePlaceId NVARCHAR(200) NULL,
    GoogleRating DECIMAL(3,2) NULL,
    GoogleRatingsCount INT NULL,
    GoogleMapsUrl NVARCHAR(1000) NULL;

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
    Status        TINYINT NOT NULL DEFAULT 1,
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
    Status      TINYINT NOT NULL DEFAULT 1,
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
    Status      TINYINT NOT NULL DEFAULT 1,
    AdminNote   NVARCHAR(1000) NULL,
    ReviewedBy  INT NULL REFERENCES Users(Id),
    RequestedAt DATETIMEOFFSET NOT NULL DEFAULT SYSDATETIMEOFFSET(),
    ReviewedAt  DATETIMEOFFSET NULL
);
CREATE INDEX IX_RiderPayoutRequests_RiderId_Status
    ON RiderPayoutRequests(RiderId, Status);
