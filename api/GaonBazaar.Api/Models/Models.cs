using Microsoft.EntityFrameworkCore;

namespace GaonBazaar.Api.Models;

public enum UserRole : byte { Customer = 1, ShopOwner = 2, Rider = 3, Admin = 4 }
public enum ShopKind : byte { Restaurant = 1, Grocery = 2, Sweets = 3 }
public enum OrderType : byte { Pickup = 1, Delivery = 2 }
/// <summary>How an item is sold in packs: by weight (g, kg) or by volume (ml, L). Price is per kg or per litre.</summary>
public enum PackUnit : byte { Weight = 1, Volume = 2 }
public enum PaymentMethod : byte { Upi = 1, Cash = 2 }
public enum PaymentStatus : byte { Pending = 0, Paid = 1, Failed = 2 }
public enum ApplicationStatus : byte { Pending = 1, Approved = 2, Rejected = 3 }
public enum RiderOfferStatus : byte { Pending = 1, Accepted = 2, Rejected = 3 }
public enum RiderPayoutStatus : byte { Pending = 1, Paid = 2, Rejected = 3 }

public enum OrderStatus : byte
{
    Placed = 1,
    Accepted = 2,
    Preparing = 3,
    Ready = 4,          // food ready: pickup customers can collect, riders can take delivery
    RiderAssigned = 5,
    PickedUp = 6,
    Delivered = 7,
    Collected = 8,      // pickup orders end here
    Rejected = 9,
    Cancelled = 10
}

public class User
{
    public int Id { get; set; }
    public string Phone { get; set; } = "";
    public string? Name { get; set; }
    public UserRole Role { get; set; } = UserRole.Customer;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class DeviceToken
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Token { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class RiderLocation
{
    public int RiderId { get; set; }
    [Precision(9, 6)] public decimal Latitude { get; set; }
    [Precision(9, 6)] public decimal Longitude { get; set; }
    public bool IsOnline { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class OtpCode
{
    public int Id { get; set; }
    public string Phone { get; set; } = "";
    public string CodeHash { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
    public bool Used { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class Shop
{
    public int Id { get; set; }
    public int OwnerUserId { get; set; }
    public string Name { get; set; } = "";
    public ShopKind Kind { get; set; }
    public string? Description { get; set; }
    public string? AddressText { get; set; }
    public string? PhotoUrl { get; set; }
    public string? GooglePlaceId { get; set; }
    [Precision(3, 2)] public decimal? GoogleRating { get; set; }
    public int? GoogleRatingsCount { get; set; }
    public string? GoogleMapsUrl { get; set; }
    [Precision(9, 6)] public decimal? Latitude { get; set; }
    [Precision(9, 6)] public decimal? Longitude { get; set; }
    public bool IsOpen { get; set; }
    public int PrepMinutes { get; set; } = 15;
    [Precision(5, 2)] public decimal CommissionPct { get; set; } = 8m;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class RestaurantApplication
{
    public int Id { get; set; }
    public int OwnerUserId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string? AddressText { get; set; }
    [Precision(9, 6)] public decimal? Latitude { get; set; }
    [Precision(9, 6)] public decimal? Longitude { get; set; }
    public string? PhotoUrl { get; set; }
    public string? GooglePlaceId { get; set; }
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Pending;
    public string? ReviewNote { get; set; }
    public int? ReviewedBy { get; set; }
    public DateTimeOffset SubmittedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReviewedAt { get; set; }
    public int? ShopId { get; set; }
    public Shop? Shop { get; set; }
}

public class MenuItem
{
    public int Id { get; set; }
    public int ShopId { get; set; }
    public int? CategoryId { get; set; }
    public string? Brand { get; set; }
    public string? Category { get; set; }
    public string Name { get; set; } = "";
    [Precision(10, 2)] public decimal Price { get; set; }
    [Precision(10, 2)] public decimal? Mrp { get; set; }
    public string? Unit { get; set; }
    public string? PhotoUrl { get; set; }
    public bool IsAvailable { get; set; } = true;
    /// <summary>true = veg, false = non-veg, null = not set (for example grocery items).</summary>
    public bool? IsVeg { get; set; }
    /// <summary>null = normal item. Weight or Volume = sold in packs and <see cref="Price"/> is per kg or per litre.</summary>
    public PackUnit? PackUnit { get; set; }
    /// <summary>Pack sizes in grams or ml, for example "500,1000". Empty = 250, 500, 1000, 2000, 5000.</summary>
    public string? PackSizes { get; set; }
    public int? StockCount { get; set; }
    public DateTimeOffset PriceUpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class Order
{
    public long Id { get; set; }
    public int CustomerId { get; set; }
    public int ShopId { get; set; }
    public OrderType OrderType { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Placed;
    [Precision(10, 2)] public decimal ItemsTotal { get; set; }
    [Precision(10, 2)] public decimal DeliveryFee { get; set; }
    [Precision(10, 2)] public decimal PlatformFee { get; set; }
    [Precision(10, 2)] public decimal BagFee { get; set; }
    [Precision(5, 2)] public decimal CommissionPct { get; set; }
    [Precision(10, 2)] public decimal CommissionAmount { get; set; }
    public bool BagRequested { get; set; }
    public bool CutleryRequested { get; set; }
    [Precision(9, 6)] public decimal? DeliveryLatitude { get; set; }
    [Precision(9, 6)] public decimal? DeliveryLongitude { get; set; }
    [Precision(8, 2)] public decimal? DeliveryDistanceKm { get; set; }
    [Precision(10, 2)] public decimal RiderFee { get; set; }
    [Precision(10, 2)] public decimal GrandTotal { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;
    public string? DeliveryAddress { get; set; }
    public string? Note { get; set; }
    public int? RiderId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<OrderItem> Items { get; set; } = new();
}

public class OrderItem
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public int MenuItemId { get; set; }
    public string Name { get; set; } = "";
    [Precision(10, 2)] public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public string? PhotoUrl { get; set; }
    public bool StockReserved { get; set; }
}

public class OrderStatusHistory
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public OrderStatus Status { get; set; }
    public int? ChangedBy { get; set; }
    public DateTimeOffset ChangedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class Payment
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public string Provider { get; set; } = "Demo";
    public string? ProviderOrderId { get; set; }
    public string? ProviderPaymentId { get; set; }
    [Precision(10, 2)] public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class RevenueLedger
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public string Category { get; set; } = "";
    [Precision(10, 2)] public decimal Amount { get; set; }
    public string SettlementStatus { get; set; } = "Pending";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? SettledAt { get; set; }
}

public class RiderFeedback
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public int CustomerId { get; set; }
    public int RiderId { get; set; }
    public byte Rating { get; set; }
    public string? Comment { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public class RiderDeliveryOffer
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public int RiderId { get; set; }
    public RiderOfferStatus Status { get; set; } = RiderOfferStatus.Pending;
    public DateTimeOffset OfferedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RespondedAt { get; set; }
}

public class RiderPayoutRequest
{
    public long Id { get; set; }
    public int RiderId { get; set; }
    [Precision(10, 2)] public decimal Amount { get; set; }
    public string UpiId { get; set; } = "";
    public RiderPayoutStatus Status { get; set; } = RiderPayoutStatus.Pending;
    public string? AdminNote { get; set; }
    public int? ReviewedBy { get; set; }
    public DateTimeOffset RequestedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReviewedAt { get; set; }
}

public class PlatformSettings
{
    public int Id { get; set; } = 1;
    public bool UpiEnabled { get; set; }
    public string MerchantVpa { get; set; } = "";
    public string MerchantName { get; set; } = "Gaon Bazaar";
    public decimal PlatformFee { get; set; } = 5m;
    public decimal BagFee { get; set; } = 5m;
    public decimal FoodCommissionPct { get; set; } = 10m;
}
