using System.Security.Claims;
using GaonBazaar.Api.Data;
using GaonBazaar.Api.Models;
using GaonBazaar.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GaonBazaar.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController(AppDb db, GooglePlacesService googlePlaces, ILogger<AdminController> logger) : ControllerBase
{
    [HttpGet("restaurant-applications/pending")]
    public async Task<IActionResult> PendingRestaurants()
    {
        var pending = await (
            from application in db.RestaurantApplications
            join owner in db.Users on application.OwnerUserId equals owner.Id
            where application.Status == ApplicationStatus.Pending
            orderby application.SubmittedAt
            select new
            {
                application.Id, application.Name, application.Description, application.AddressText,
                application.PhotoUrl, application.GooglePlaceId, application.SubmittedAt,
                OwnerName = owner.Name, OwnerPhone = owner.Phone
            }).ToListAsync();
        return Ok(pending);
    }

    [HttpPost("restaurant-applications/{id:int}/approve")]
    public async Task<IActionResult> ApproveRestaurant(int id, CancellationToken cancellationToken)
    {
        var application = await db.RestaurantApplications.FindAsync(id);
        if (application is null) return NotFound();
        if (application.Status != ApplicationStatus.Pending)
            return Conflict(ApiError.Of("APPLICATION_ALREADY_REVIEWED", "This application has already been reviewed"));

        var owner = await db.Users.FindAsync(application.OwnerUserId);
        if (owner is null) return Conflict(ApiError.Of("APPLICATION_OWNER_MISSING", "The applicant account no longer exists"));

        GooglePlaceRating? googleRating = null;
        var ratingWarning = (string?)null;
        if (!string.IsNullOrWhiteSpace(application.GooglePlaceId))
        {
            try
            {
                googleRating = await googlePlaces.GetRatingAsync(application.GooglePlaceId, cancellationToken);
            }
            catch (HttpRequestException exception)
            {
                logger.LogWarning(exception, "Could not retrieve Google Places rating for application {ApplicationId}", id);
                ratingWarning = "Restaurant approved, but Google rating could not be loaded.";
            }
        }

        var shop = new Shop
        {
            OwnerUserId = owner.Id,
            Name = application.Name,
            Kind = ShopKind.Restaurant,
            Description = application.Description,
            AddressText = application.AddressText,
            Latitude = application.Latitude ?? googleRating?.Latitude,
            Longitude = application.Longitude ?? googleRating?.Longitude,
            PhotoUrl = application.PhotoUrl,
            GooglePlaceId = application.GooglePlaceId,
            GoogleRating = googleRating?.Rating,
            GoogleRatingsCount = googleRating?.RatingsCount,
            GoogleMapsUrl = googleRating?.MapsUrl,
            IsActive = true
        };
        db.Shops.Add(shop);
        owner.Role = UserRole.ShopOwner;
        application.Status = ApplicationStatus.Approved;
        application.ReviewedBy = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        application.ReviewedAt = DateTimeOffset.UtcNow;
        application.Shop = shop;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { application.Id, application.ShopId, ratingWarning });
    }

    public record RejectRestaurantRequest(string? Note);

    [HttpPost("restaurant-applications/{id:int}/reject")]
    public async Task<IActionResult> RejectRestaurant(int id, RejectRestaurantRequest req)
    {
        var application = await db.RestaurantApplications.FindAsync(id);
        if (application is null) return NotFound();
        if (application.Status != ApplicationStatus.Pending)
            return Conflict(ApiError.Of("APPLICATION_ALREADY_REVIEWED", "This application has already been reviewed"));

        application.Status = ApplicationStatus.Rejected;
        application.ReviewNote = req.Note?.Trim();
        application.ReviewedBy = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        application.ReviewedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return Ok(new { application.Id, status = application.Status.ToString() });
    }

    [HttpGet("withdrawals/pending")]
    public async Task<IActionResult> PendingWithdrawals()
    {
        var requests = await (
            from payout in db.RiderPayoutRequests
            join rider in db.Users on payout.RiderId equals rider.Id
            where payout.Status == RiderPayoutStatus.Pending
            orderby payout.RequestedAt
            select new
            {
                payout.Id, payout.Amount, payout.UpiId, payout.RequestedAt,
                RiderName = rider.Name, RiderPhone = rider.Phone
            }).ToListAsync();
        return Ok(requests);
    }

    [HttpPut("withdrawals/{id:long}/paid")]
    public async Task<IActionResult> MarkWithdrawalPaid(long id)
    {
        var payout = await db.RiderPayoutRequests.FindAsync(id);
        if (payout is null) return NotFound();
        if (payout.Status != RiderPayoutStatus.Pending)
            return Conflict(ApiError.Of("WITHDRAWAL_ALREADY_REVIEWED", "This withdrawal was already reviewed"));
        payout.Status = RiderPayoutStatus.Paid;
        payout.ReviewedBy = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        payout.ReviewedAt = DateTimeOffset.UtcNow;
        payout.AdminNote = "Marked paid by admin";
        await db.SaveChangesAsync();
        return Ok(new { payout.Id, status = payout.Status.ToString() });
    }

    public record RejectWithdrawalRequest(string? Note);

    [HttpPut("withdrawals/{id:long}/reject")]
    public async Task<IActionResult> RejectWithdrawal(long id, RejectWithdrawalRequest request)
    {
        var payout = await db.RiderPayoutRequests.FindAsync(id);
        if (payout is null) return NotFound();
        if (payout.Status != RiderPayoutStatus.Pending)
            return Conflict(ApiError.Of("WITHDRAWAL_ALREADY_REVIEWED", "This withdrawal was already reviewed"));
        payout.Status = RiderPayoutStatus.Rejected;
        payout.AdminNote = request.Note?.Trim();
        payout.ReviewedBy = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        payout.ReviewedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return Ok(new { payout.Id, status = payout.Status.ToString() });
    }

    [HttpGet("riders/{riderId:int}/feedback")]
    public async Task<IActionResult> RiderFeedback(int riderId)
    {
        var feedback = await db.RiderFeedback.Where(item => item.RiderId == riderId)
            .OrderByDescending(item => item.CreatedAt)
            .Select(item => new { item.Rating, item.Comment, item.CreatedAt })
            .ToListAsync();
        return Ok(new
        {
            feedbackCount = feedback.Count,
            averageRating = feedback.Count == 0 ? (double?)null : feedback.Average(item => item.Rating),
            feedback
        });
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var deliveredStatuses = new[] { OrderStatus.Delivered, OrderStatus.Collected };
        var orders = await db.Orders
            .Where(o => o.Status != OrderStatus.Rejected && o.Status != OrderStatus.Cancelled)
            .ToListAsync();

        var completed = orders.Where(o => deliveredStatuses.Contains(o.Status)).ToList();
        var ledger = await db.RevenueLedger.ToListAsync();
        var settings = await db.PlatformSettings.FindAsync(1) ?? new PlatformSettings();

        return Ok(new
        {
            totalOrders = orders.Count,
            completedOrders = completed.Count,
            grossSales = orders.Sum(o => o.ItemsTotal),
            customerCollected = orders.Sum(o => o.GrandTotal),
            platformFeeEarnings = ledger.Where(x => x.Category == "PlatformFee").Sum(x => x.Amount),
            foodCommissionEarnings = ledger.Where(x => x.Category == "FoodCommission").Sum(x => x.Amount),
            bagFeeEarnings = ledger.Where(x => x.Category == "BagFee").Sum(x => x.Amount),
            ownerAccountCredit = ledger.Sum(x => x.Amount),
            settings
        });
    }

    public record PaymentSettingsRequest(bool UpiEnabled, string MerchantVpa, string MerchantName);

    [HttpPut("payment-settings")]
    public async Task<IActionResult> UpdatePaymentSettings(PaymentSettingsRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.MerchantVpa))
            return BadRequest(ApiError.Of("UPI_VPA_REQUIRED", "UPI VPA is required"));

        var settings = await db.PlatformSettings.FindAsync(1);
        if (settings is null)
        {
            settings = new PlatformSettings { Id = 1 };
            db.PlatformSettings.Add(settings);
        }
        settings.UpiEnabled = req.UpiEnabled;
        settings.MerchantVpa = req.MerchantVpa.Trim();
        settings.MerchantName = string.IsNullOrWhiteSpace(req.MerchantName) ? "Gaon Bazaar" : req.MerchantName.Trim();
        await db.SaveChangesAsync();
        return Ok(settings);
    }
}
