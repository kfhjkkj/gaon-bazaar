using GaonBazaar.Api.Data;
using GaonBazaar.Api.Hubs;
using GaonBazaar.Api.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace GaonBazaar.Api.Services;

public sealed class RiderDispatchService(
    AppDb db,
    IHubContext<OrderHub> hub,
    IPushNotifications push,
    IConfiguration configuration)
{
    private static readonly OrderStatus[] ActiveDeliveryStatuses = [OrderStatus.RiderAssigned, OrderStatus.PickedUp];
    private static readonly TimeSpan LocationFreshness = TimeSpan.FromMinutes(2);

    public async Task<int?> OfferNextAsync(Order order, CancellationToken cancellationToken = default)
    {
        var shop = await db.Shops.FindAsync([order.ShopId], cancellationToken);
        if (shop?.Latitude is null || shop.Longitude is null) return null;

        var radiusKm = Math.Clamp(configuration.GetValue<double>("RiderDispatch:RadiusKm", 4), 2, 4);
        var cutoff = DateTimeOffset.UtcNow - LocationFreshness;
        var offeredRiders = await db.RiderDeliveryOffers
            .Where(offer => offer.OrderId == order.Id)
            .Select(offer => offer.RiderId)
            .ToListAsync(cancellationToken);
        var busyRiders = await db.Orders
            .Where(existing => existing.RiderId != null && ActiveDeliveryStatuses.Contains(existing.Status))
            .Select(existing => existing.RiderId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);
        var locations = await db.RiderLocations
            .Where(location => location.IsOnline && location.UpdatedAt >= cutoff
                && !offeredRiders.Contains(location.RiderId) && !busyRiders.Contains(location.RiderId))
            .ToListAsync(cancellationToken);

        var nearest = locations
            .Select(location => new
            {
                location.RiderId,
                DistanceKm = DistanceKm(
                    (double)shop.Latitude.Value, (double)shop.Longitude.Value,
                    (double)location.Latitude, (double)location.Longitude)
            })
            .Where(rider => rider.DistanceKm <= radiusKm)
            .OrderBy(rider => rider.DistanceKm)
            .FirstOrDefault();
        if (nearest is null) return null;

        db.RiderDeliveryOffers.Add(new RiderDeliveryOffer { OrderId = order.Id, RiderId = nearest.RiderId });
        await db.SaveChangesAsync(cancellationToken);
        await hub.Clients.Group($"rider-{nearest.RiderId}")
            .SendAsync("DeliveryAvailable", new { orderId = order.Id, distanceKm = Math.Round(nearest.DistanceKm, 1) }, cancellationToken);
        await push.SendToUsersAsync(
            [nearest.RiderId],
            "Nearby delivery",
            $"Order #{order.Id} · ₹{order.RiderFee:0.00} rider fee · accept or decline",
            new Dictionary<string, string> { ["type"] = "delivery_offer", ["orderId"] = order.Id.ToString() });
        return nearest.RiderId;
    }

    public async Task ExpirePendingOffersAsync(CancellationToken cancellationToken)
    {
        var timeoutSeconds = Math.Clamp(configuration.GetValue<int>("RiderDispatch:OfferTimeoutSeconds", 30), 10, 300);
        var cutoff = DateTimeOffset.UtcNow - TimeSpan.FromSeconds(timeoutSeconds);
        var orderIds = await db.RiderDeliveryOffers
            .Where(offer => offer.Status == RiderOfferStatus.Pending && offer.OfferedAt <= cutoff)
            .Select(offer => offer.OrderId)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var orderId in orderIds)
        {
            var offer = await db.RiderDeliveryOffers
                .Where(item => item.OrderId == orderId && item.Status == RiderOfferStatus.Pending)
                .OrderByDescending(item => item.OfferedAt)
                .FirstOrDefaultAsync(cancellationToken);
            if (offer is null || offer.OfferedAt > cutoff) continue;

            offer.Status = RiderOfferStatus.Rejected;
            offer.RespondedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);

            var order = await db.Orders.FindAsync([orderId], cancellationToken);
            if (order is not null && order.Status == OrderStatus.Ready && order.RiderId is null)
                await OfferNextAsync(order, cancellationToken);
        }
    }

    public static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double earthRadiusKm = 6371d;
        static double Radians(double degrees) => degrees * Math.PI / 180d;
        var dLat = Radians(lat2 - lat1);
        var dLon = Radians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
              + Math.Cos(Radians(lat1)) * Math.Cos(Radians(lat2))
              * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return earthRadiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}
