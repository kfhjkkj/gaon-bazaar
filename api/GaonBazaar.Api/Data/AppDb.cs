using GaonBazaar.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GaonBazaar.Api.Data;

public class AppDb(DbContextOptions<AppDb> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<DeviceToken> DeviceTokens => Set<DeviceToken>();
    public DbSet<RiderLocation> RiderLocations => Set<RiderLocation>();
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();
    public DbSet<Shop> Shops => Set<Shop>();
    public DbSet<RestaurantApplication> RestaurantApplications => Set<RestaurantApplication>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderStatusHistory> OrderStatusHistory => Set<OrderStatusHistory>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<RevenueLedger> RevenueLedger => Set<RevenueLedger>();
    public DbSet<PlatformSettings> PlatformSettings => Set<PlatformSettings>();
    public DbSet<RiderFeedback> RiderFeedback => Set<RiderFeedback>();
    public DbSet<RiderDeliveryOffer> RiderDeliveryOffers => Set<RiderDeliveryOffer>();
    public DbSet<RiderPayoutRequest> RiderPayoutRequests => Set<RiderPayoutRequest>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Phone).IsUnique();
        b.Entity<MenuItem>().Property(m => m.Brand).HasMaxLength(80);
        b.Entity<MenuItem>().Property(m => m.Category).HasMaxLength(80);
        b.Entity<Order>().HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId);
        b.Entity<RiderFeedback>().HasIndex(f => f.OrderId).IsUnique();
        b.Entity<DeviceToken>().HasIndex(t => t.Token).IsUnique();
        b.Entity<RiderLocation>().HasKey(l => l.RiderId);
        b.Entity<RiderDeliveryOffer>().HasIndex(o => new { o.OrderId, o.RiderId }).IsUnique();
        b.Entity<RestaurantApplication>().HasOne(a => a.Shop).WithMany().HasForeignKey(a => a.ShopId);
    }
}
