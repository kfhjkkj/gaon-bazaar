using System.Data;
using System.Security.Claims;
using GaonBazaar.Api.Data;
using GaonBazaar.Api.Hubs;
using GaonBazaar.Api.Models;
using GaonBazaar.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace GaonBazaar.Api.Controllers;

/// <summary>What a delivery rider sees: deliveries waiting to be taken, and the ones they are carrying.</summary>
[ApiController]
[Route("api/rider")]
[Authorize(Roles = "Rider,Admin")]
public class RiderController(AppDb db, RiderDispatchService dispatch, IHubContext<OrderHub> hub) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>
    /// "available": delivery orders that are Ready and have no rider yet.
    /// "mine": deliveries this rider has taken and not finished (with the customer's phone, so the rider can call).
    /// Taking a delivery uses PUT api/orders/{id}/status with RiderAssigned, the first rider to ask gets it.
    /// </summary>
    [HttpGet("deliveries")]
    public async Task<IActionResult> Deliveries()
    {
        var uid = UserId;
        var carrying = new[] { OrderStatus.RiderAssigned, OrderStatus.PickedUp };

        var rows = await (
            from o in db.Orders
            join s in db.Shops on o.ShopId equals s.Id
            join c in db.Users on o.CustomerId equals c.Id
            where o.OrderType == OrderType.Delivery
                  && ((o.Status == OrderStatus.Ready && o.RiderId == null)
                      && db.RiderDeliveryOffers.Any(offer =>
                          offer.OrderId == o.Id && offer.RiderId == uid && offer.Status == RiderOfferStatus.Pending)
                      || (o.RiderId == uid && carrying.Contains(o.Status)))
            orderby o.CreatedAt
            select new DeliveryRow
            {
                Id = o.Id, Status = o.Status, GrandTotal = o.GrandTotal, DeliveryFee = o.DeliveryFee,
                RiderFee = o.RiderFee, DeliveryDistanceKm = o.DeliveryDistanceKm,
                PaymentMethod = o.PaymentMethod, DeliveryAddress = o.DeliveryAddress, Note = o.Note, RiderId = o.RiderId,
                ItemCount = o.Items.Sum(i => i.Quantity),
                ShopName = s.Name, ShopAddress = s.AddressText, ShopLatitude = s.Latitude, ShopLongitude = s.Longitude,
                CustomerName = c.Name, CustomerPhone = c.Phone
            }).ToListAsync();

        var startOfDay = new DateTimeOffset(DateTimeOffset.UtcNow.Date, TimeSpan.Zero);
        var deliveredToday = await db.Orders.CountAsync(o =>
            o.RiderId == uid && o.Status == OrderStatus.Delivered && o.UpdatedAt >= startOfDay);

        return Ok(new
        {
            Available = rows.Where(r => r.RiderId == null).Select(r => Shape(r, includeCustomer: false)),
            Mine = rows.Where(r => r.RiderId == uid).Select(r => Shape(r, includeCustomer: true)),
            DeliveredToday = deliveredToday
        });
    }

    public record LocationRequest(decimal Latitude, decimal Longitude, bool IsOnline = true);

    [HttpPut("location")]
    public async Task<IActionResult> UpdateLocation(LocationRequest request, CancellationToken cancellationToken)
    {
        if (request.Latitude is < -90 or > 90 || request.Longitude is < -180 or > 180)
            return BadRequest(ApiError.Of("LOCATION_INVALID", "Latitude or longitude is out of range"));
        var location = await db.RiderLocations.FindAsync(UserId);
        if (location is null)
        {
            location = new RiderLocation { RiderId = UserId };
            db.RiderLocations.Add(location);
        }
        location.Latitude = request.Latitude;
        location.Longitude = request.Longitude;
        location.IsOnline = request.IsOnline;
        location.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var activeOrders = await db.Orders
            .Where(order => order.RiderId == UserId
                && (order.Status == OrderStatus.RiderAssigned || order.Status == OrderStatus.PickedUp))
            .Select(order => order.Id)
            .ToListAsync(cancellationToken);
        foreach (var orderId in activeOrders)
        {
            await hub.Clients.Group($"order-{orderId}").SendAsync("RiderLocationUpdated", new
            {
                orderId,
                latitude = request.IsOnline ? location.Latitude : (decimal?)null,
                longitude = request.IsOnline ? location.Longitude : (decimal?)null,
                updatedAt = location.UpdatedAt
            }, cancellationToken);
        }
        if (request.IsOnline)
        {
            var readyOrders = await db.Orders
                .Where(order => order.OrderType == OrderType.Delivery
                    && order.Status == OrderStatus.Ready && order.RiderId == null
                    && !db.RiderDeliveryOffers.Any(offer =>
                        offer.OrderId == order.Id && offer.Status == RiderOfferStatus.Pending))
                .ToListAsync(cancellationToken);
            foreach (var order in readyOrders)
                await dispatch.OfferNextAsync(order, cancellationToken);
        }
        return Ok(new { location.IsOnline, location.UpdatedAt });
    }

    [HttpPost("deliveries/{orderId:long}/decline")]
    public async Task<IActionResult> Decline(long orderId, CancellationToken cancellationToken)
    {
        var offer = await db.RiderDeliveryOffers.FirstOrDefaultAsync(
            item => item.OrderId == orderId && item.RiderId == UserId && item.Status == RiderOfferStatus.Pending,
            cancellationToken);
        if (offer is null) return NotFound(ApiError.Of("RIDER_OFFER_NOT_FOUND", "This delivery offer is no longer available"));

        var order = await db.Orders.FindAsync([orderId], cancellationToken);
        if (order is null || order.Status != OrderStatus.Ready || order.RiderId is not null)
            return Conflict(ApiError.Of("RIDER_TAKEN", "This delivery is no longer available"));

        offer.Status = RiderOfferStatus.Rejected;
        offer.RespondedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var nextRiderId = await dispatch.OfferNextAsync(order, cancellationToken);
        return Ok(new { declined = true, reassigned = nextRiderId is not null });
    }

    [HttpGet("earnings")]
    public async Task<IActionResult> Earnings()
    {
        var uid = UserId;
        var earned = await db.Orders
            .Where(order => order.RiderId == uid && order.Status == OrderStatus.Delivered)
            .SumAsync(order => (decimal?)order.RiderFee) ?? 0m;
        var payouts = await db.RiderPayoutRequests.Where(request => request.RiderId == uid).ToListAsync();
        var reserved = payouts.Where(request => request.Status is RiderPayoutStatus.Pending or RiderPayoutStatus.Paid)
            .Sum(request => request.Amount);
        return Ok(new
        {
            earned,
            pending = payouts.Where(request => request.Status == RiderPayoutStatus.Pending).Sum(request => request.Amount),
            withdrawn = payouts.Where(request => request.Status == RiderPayoutStatus.Paid).Sum(request => request.Amount),
            available = Math.Max(0, earned - reserved),
            payouts = payouts.OrderByDescending(request => request.RequestedAt).Take(20)
                .Select(request => new
                {
                    request.Id, request.Amount, request.UpiId, Status = request.Status.ToString(),
                    request.AdminNote, request.RequestedAt, request.ReviewedAt
                })
        });
    }

    [HttpGet("feedback/mine")]
    public async Task<IActionResult> MyFeedback()
    {
        var feedback = await db.RiderFeedback.Where(item => item.RiderId == UserId)
            .OrderByDescending(item => item.CreatedAt)
            .Select(item => new { item.Rating, item.Comment, item.CreatedAt })
            .ToListAsync();
        return Ok(new
        {
            feedbackCount = feedback.Count,
            averageRating = feedback.Count == 0 ? (double?)null : feedback.Average(item => item.Rating),
            recent = feedback.Take(20)
        });
    }

    public record PayoutRequest(decimal Amount, string UpiId);

    [HttpPost("withdrawals")]
    public async Task<IActionResult> RequestWithdrawal(PayoutRequest request, CancellationToken cancellationToken)
    {
        if (request.Amount <= 0 || decimal.Round(request.Amount, 2) != request.Amount)
            return BadRequest(ApiError.Of("WITHDRAWAL_AMOUNT_INVALID", "Enter a withdrawal amount greater than zero"));
        if (!System.Text.RegularExpressions.Regex.IsMatch(request.UpiId.Trim(), @"^[\w.-]{2,256}@[A-Za-z][A-Za-z0-9]{1,63}$"))
            return BadRequest(ApiError.Of("WITHDRAWAL_UPI_INVALID", "Enter a valid UPI ID"));

        var uid = UserId;
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        var earned = await db.Orders
            .Where(order => order.RiderId == uid && order.Status == OrderStatus.Delivered)
            .SumAsync(order => (decimal?)order.RiderFee, cancellationToken) ?? 0m;
        var reserved = await db.RiderPayoutRequests
            .Where(payout => payout.RiderId == uid
                && (payout.Status == RiderPayoutStatus.Pending || payout.Status == RiderPayoutStatus.Paid))
            .SumAsync(payout => (decimal?)payout.Amount, cancellationToken) ?? 0m;
        var available = Math.Max(0, earned - reserved);
        if (request.Amount > available)
            return BadRequest(ApiError.Of("WITHDRAWAL_INSUFFICIENT", "Withdrawal exceeds your available earnings"));

        var payout = new RiderPayoutRequest { RiderId = uid, Amount = request.Amount, UpiId = request.UpiId.Trim() };
        db.RiderPayoutRequests.Add(payout);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }
        return Ok(new { payout.Id, amount = payout.Amount, status = payout.Status.ToString() });
    }

    /// <summary>A rider sees the customer's name and phone only after taking the delivery.</summary>
    private static object Shape(DeliveryRow r, bool includeCustomer) => new
    {
        r.Id,
        Status = r.Status.ToString(),
        r.GrandTotal,
        r.DeliveryFee,
        r.RiderFee,
        r.DeliveryDistanceKm,
        PaymentMethod = r.PaymentMethod.ToString(),
        r.DeliveryAddress,
        r.Note,
        r.ItemCount,
        r.ShopName,
        r.ShopAddress,
        r.ShopLatitude,
        r.ShopLongitude,
        CustomerName = includeCustomer ? r.CustomerName : null,
        CustomerPhone = includeCustomer ? r.CustomerPhone : null
    };

    private class DeliveryRow
    {
        public long Id { get; set; }
        public OrderStatus Status { get; set; }
        public decimal GrandTotal { get; set; }
        public decimal DeliveryFee { get; set; }
        public decimal RiderFee { get; set; }
        public decimal? DeliveryDistanceKm { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public string? DeliveryAddress { get; set; }
        public string? Note { get; set; }
        public int? RiderId { get; set; }
        public int ItemCount { get; set; }
        public string ShopName { get; set; } = "";
        public string? ShopAddress { get; set; }
        public decimal? ShopLatitude { get; set; }
        public decimal? ShopLongitude { get; set; }
        public string? CustomerName { get; set; }
        public string CustomerPhone { get; set; } = "";
    }
}
