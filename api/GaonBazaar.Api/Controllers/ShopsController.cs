using System.Security.Claims;
using System.Text;
using GaonBazaar.Api.Data;
using GaonBazaar.Api.Models;
using GaonBazaar.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GaonBazaar.Api.Controllers;

[ApiController]
[Route("api")]
public class ShopsController(AppDb db, IImageStorage images) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public record CreateShopRequest(string OwnerPhone, string Name, ShopKind Kind, string? Description,
        string? AddressText, decimal? Latitude, decimal? Longitude, int PrepMinutes);
    public record CreateMenuItemRequest(string Name, decimal Price, string? Unit, string? PhotoUrl, int? StockCount = null, bool? IsVeg = null,
        PackUnit? PackUnit = null, string? PackSizes = null, decimal? Mrp = null,
        string? Brand = null, string? Category = null);
    public record UpdateMenuItemRequest(string Name, decimal Price, string? Unit, string? PhotoUrl,
        int? StockCount, bool IsAvailable, bool? IsVeg, decimal? Mrp = null,
        string? Brand = null, string? Category = null, PackUnit? PackUnit = null, string? PackSizes = null);
    public record OpenRequest(bool IsOpen);
    public record AvailabilityRequest(bool IsAvailable);
    public record RestaurantApplicationRequest(string Name, string? Description, string? AddressText,
        decimal? Latitude, decimal? Longitude, string? PhotoUrl, string? GooglePlaceId);

    // ---- Customers: browse ----------------------------------------------------------

    [HttpGet("shops")]
    public async Task<IActionResult> List([FromQuery] ShopKind? kind)
    {
        var q = db.Shops.Where(s => s.IsActive);
        if (kind is not null) q = q.Where(s => s.Kind == kind);
        var shops = await q.OrderByDescending(s => s.IsOpen).ThenBy(s => s.Name)
            .Select(s => new { s.Id, s.Name, Kind = s.Kind.ToString(), s.Description, s.AddressText,
                s.Latitude, s.Longitude, s.PhotoUrl, s.GoogleRating, s.GoogleRatingsCount, s.GoogleMapsUrl,
                s.IsOpen, s.PrepMinutes })
            .ToListAsync();
        return Ok(shops);
    }

    [HttpGet("shops/{id:int}/menu")]
    public async Task<IActionResult> Menu(int id)
    {
        var shop = await db.Shops.FindAsync(id);
        if (shop is null || !shop.IsActive) return NotFound();
        var rows = await db.MenuItems.Where(m => m.ShopId == id)
            .OrderBy(m => m.Category).ThenBy(m => m.Brand).ThenBy(m => m.Name)
            .ToListAsync();
        var items = rows.Select(m => new
        {
            m.Id, m.Name, m.Brand, m.Category, m.Price, m.Mrp, m.Unit, m.PhotoUrl, m.IsAvailable, m.IsVeg, m.StockCount, m.PriceUpdatedAt,
            PackUnit = m.PackUnit?.ToString(),
            PackSizes = m.PackUnit is null ? Array.Empty<int>() : PackRules.Sizes(m.PackSizes)
        });
        return Ok(new
        {
            shop = new
            {
                shop.Id, shop.Name, Kind = shop.Kind.ToString(), shop.Description, shop.IsOpen, shop.AddressText,
                shop.Latitude, shop.Longitude, shop.PhotoUrl, shop.GoogleRating, shop.GoogleRatingsCount,
                shop.GoogleMapsUrl, shop.PrepMinutes
            },
            items
        });
    }

    [Authorize(Roles = "Customer")]
    [HttpGet("shops/applications/mine")]
    public async Task<IActionResult> MyApplications()
    {
        var applications = await db.RestaurantApplications
            .Where(a => a.OwnerUserId == UserId)
            .OrderByDescending(a => a.SubmittedAt)
            .Select(a => new
            {
                a.Id, a.Name, Status = a.Status.ToString(), a.ReviewNote, a.SubmittedAt,
                a.ReviewedAt, a.ShopId
            })
            .ToListAsync();
        return Ok(applications);
    }

    [Authorize(Roles = "Customer")]
    [HttpPost("shops/applications")]
    public async Task<IActionResult> ApplyForRestaurant(RestaurantApplicationRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(ApiError.Of("SHOP_NAME_REQUIRED", "Shop name is required"));
        if (await db.RestaurantApplications.AnyAsync(a =>
                a.OwnerUserId == UserId && a.Status == ApplicationStatus.Pending))
            return Conflict(ApiError.Of("APPLICATION_PENDING", "You already have an application waiting for review"));
        if (await db.Shops.AnyAsync(s => s.OwnerUserId == UserId))
            return Conflict(ApiError.Of("SHOP_ALREADY_EXISTS", "Your account already has an approved shop"));

        var application = new RestaurantApplication
        {
            OwnerUserId = UserId,
            Name = req.Name.Trim(),
            Description = req.Description?.Trim(),
            AddressText = req.AddressText?.Trim(),
            Latitude = req.Latitude,
            Longitude = req.Longitude,
            PhotoUrl = req.PhotoUrl?.Trim(),
            GooglePlaceId = req.GooglePlaceId?.Trim()
        };
        db.RestaurantApplications.Add(application);
        await db.SaveChangesAsync();
        return Ok(new { application.Id, status = application.Status.ToString() });
    }

    [Authorize(Roles = "Customer,ShopOwner")]
    [HttpPost("shops/application-images")]
    [RequestSizeLimit(5_242_880)]
    public async Task<IActionResult> UploadApplicationImage(IFormFile image, CancellationToken cancellationToken)
    {
        var upload = await UploadImageAsync(image, cancellationToken);
        return upload is null ? BadRequest(ApiError.Of("IMAGE_INVALID", "Upload a valid JPEG, PNG or WebP image up to 5 MB"))
            : Ok(new { url = upload });
    }

    [Authorize(Roles = "ShopOwner,Admin")]
    [HttpPost("shops/{id:int}/menu-images")]
    [RequestSizeLimit(5_242_880)]
    public async Task<IActionResult> UploadMenuImage(int id, IFormFile image, CancellationToken cancellationToken)
    {
        if (await OwnedShop(id) is null) return Forbid();
        var upload = await UploadImageAsync(image, cancellationToken);
        return upload is null ? BadRequest(ApiError.Of("IMAGE_INVALID", "Upload a valid JPEG, PNG or WebP image up to 5 MB"))
            : Ok(new { url = upload });
    }

    // ---- Shop owner: manage own shop ----------------------------------------------------

    [Authorize(Roles = "ShopOwner,Admin")]
    [HttpGet("my/shop")]
    public async Task<IActionResult> MyShop()
    {
        var shop = await db.Shops.FirstOrDefaultAsync(s => s.OwnerUserId == UserId);
        return shop is null ? NotFound() : Ok(shop);
    }

    [Authorize(Roles = "ShopOwner,Admin")]
    [HttpPut("shops/{id:int}/open")]
    public async Task<IActionResult> SetOpen(int id, OpenRequest req)
    {
        var shop = await OwnedShop(id);
        if (shop is null) return Forbid();
        shop.IsOpen = req.IsOpen;
        await db.SaveChangesAsync();
        return Ok(new { shop.Id, shop.IsOpen });
    }

    [Authorize(Roles = "ShopOwner,Admin")]
    [HttpPost("shops/{id:int}/menu")]
    public async Task<IActionResult> AddMenuItem(int id, CreateMenuItemRequest req)
    {
        var shop = await OwnedShop(id);
        if (shop is null) return Forbid();
        if (string.IsNullOrWhiteSpace(req.Name) || req.Price <= 0 || decimal.Round(req.Price, 2) != req.Price)
            return BadRequest(ApiError.Of("MENU_ITEM_INVALID", "Name and a price above 0 are required"));
        if (req.Brand?.Length > 80 || req.Category?.Length > 80)
            return BadRequest(ApiError.Of("MENU_ITEM_INVALID", "Brand and category must be 80 characters or fewer"));
        if (req.Mrp is { } createMrp && (createMrp <= req.Price || decimal.Round(createMrp, 2) != createMrp))
            return BadRequest(ApiError.Of("MENU_MRP_INVALID", "MRP must be greater than the selling price"));
        if (req.StockCount < 0)
            return BadRequest(ApiError.Of("MENU_STOCK_INVALID", "Stock cannot be negative"));
        var item = new MenuItem
        {
            ShopId = id, Name = req.Name.Trim(), Price = req.Price, Mrp = req.Mrp, Unit = req.Unit?.Trim(),
            Brand = req.Brand?.Trim(), Category = req.Category?.Trim(),
            PhotoUrl = req.PhotoUrl, StockCount = req.StockCount, IsAvailable = req.StockCount is null or > 0, IsVeg = req.IsVeg,
            PackUnit = req.PackUnit, PackSizes = req.PackUnit is null ? null : PackRules.Normalize(req.PackSizes)
        };
        db.MenuItems.Add(item);
        await db.SaveChangesAsync();
        return Ok(new { item.Id });
    }

    [Authorize(Roles = "ShopOwner,Admin")]
    [HttpPut("shops/{shopId:int}/menu/{itemId:int}")]
    public async Task<IActionResult> UpdateMenuItem(int shopId, int itemId, UpdateMenuItemRequest req)
    {
        if (await OwnedShop(shopId) is null) return Forbid();
        var item = await db.MenuItems.FirstOrDefaultAsync(m => m.Id == itemId && m.ShopId == shopId);
        if (item is null) return NotFound();
        if (string.IsNullOrWhiteSpace(req.Name) || req.Price <= 0 || decimal.Round(req.Price, 2) != req.Price)
            return BadRequest(ApiError.Of("MENU_ITEM_INVALID", "Name and a price above 0 are required"));
        if (req.Brand?.Length > 80 || req.Category?.Length > 80)
            return BadRequest(ApiError.Of("MENU_ITEM_INVALID", "Brand and category must be 80 characters or fewer"));
        if (req.Mrp is { } updateMrp && (updateMrp <= req.Price || decimal.Round(updateMrp, 2) != updateMrp))
            return BadRequest(ApiError.Of("MENU_MRP_INVALID", "MRP must be greater than the selling price"));
        if (req.StockCount < 0)
            return BadRequest(ApiError.Of("MENU_STOCK_INVALID", "Stock cannot be negative"));

        if (item.Price != req.Price || item.Mrp != req.Mrp) item.PriceUpdatedAt = DateTimeOffset.UtcNow;
        item.Name = req.Name.Trim();
        item.Brand = req.Brand?.Trim();
        item.Category = req.Category?.Trim();
        item.Price = req.Price;
        item.Mrp = req.Mrp;
        item.Unit = req.Unit?.Trim();
        item.PhotoUrl = req.PhotoUrl?.Trim();
        item.StockCount = req.StockCount;
        item.IsAvailable = req.IsAvailable && (req.StockCount is null or > 0);
        item.IsVeg = req.IsVeg;
        item.PackUnit = req.PackUnit;
        item.PackSizes = req.PackUnit is null ? null : PackRules.Normalize(req.PackSizes);
        await db.SaveChangesAsync();
        return Ok(new { item.Id, item.Price, item.Mrp, item.StockCount, item.IsAvailable, item.PriceUpdatedAt });
    }

    [Authorize(Roles = "ShopOwner,Admin")]
    [HttpPut("menu-items/{id:int}/availability")]
    public async Task<IActionResult> SetAvailability(int id, AvailabilityRequest req)
    {
        var item = await db.MenuItems.FindAsync(id);
        if (item is null) return NotFound();
        if (await OwnedShop(item.ShopId) is null) return Forbid();
        if (req.IsAvailable && item.StockCount is 0)
            return BadRequest(ApiError.Of("MENU_STOCK_EMPTY", "Add stock before marking this item available"));
        item.IsAvailable = req.IsAvailable;
        await db.SaveChangesAsync();
        return Ok(new { item.Id, item.IsAvailable });
    }

    // ---- Admin ----------------------------------------------------------------------------

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/shops")]
    public async Task<IActionResult> CreateShop(CreateShopRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name)) return BadRequest(ApiError.Of("SHOP_NAME_REQUIRED", "Shop name is required"));
        var owner = await db.Users.FirstOrDefaultAsync(u => u.Phone == req.OwnerPhone);
        if (owner is null)
        {
            owner = new User { Phone = req.OwnerPhone, Role = UserRole.ShopOwner };
            db.Users.Add(owner);
            await db.SaveChangesAsync();
        }
        else if (owner.Role == UserRole.Customer)
        {
            owner.Role = UserRole.ShopOwner;
        }
        var shop = new Shop
        {
            OwnerUserId = owner.Id, Name = req.Name.Trim(), Kind = req.Kind, Description = req.Description,
            AddressText = req.AddressText, Latitude = req.Latitude, Longitude = req.Longitude,
            PrepMinutes = req.PrepMinutes <= 0 ? 15 : req.PrepMinutes
        };
        db.Shops.Add(shop);
        await db.SaveChangesAsync();
        return Ok(new { shop.Id });
    }

    private async Task<Shop?> OwnedShop(int shopId)
    {
        var shop = await db.Shops.FindAsync(shopId);
        if (shop is null) return null;
        return shop.OwnerUserId == UserId || User.IsInRole("Admin") ? shop : null;
    }

    private async Task<string?> UploadImageAsync(IFormFile image, CancellationToken cancellationToken)
    {
        if (image is null || image.Length is <= 0 or > 5_242_880)
            return null;

        var signature = new byte[12];
        await using var stream = image.OpenReadStream();
        var bytesRead = await stream.ReadAsync(signature, cancellationToken);
        var (contentType, extension) = ImageType(signature.AsSpan(0, bytesRead));
        if (contentType is null || extension is null) return null;
        stream.Position = 0;
        return await images.UploadAsync(stream, contentType, extension, cancellationToken);
    }

    private static (string? ContentType, string? Extension) ImageType(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return ("image/jpeg", ".jpg");
        if (bytes.Length >= 8 && bytes[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            return ("image/png", ".png");
        if (bytes.Length >= 12 && Encoding.ASCII.GetString(bytes[..4]) == "RIFF"
            && Encoding.ASCII.GetString(bytes[8..12]) == "WEBP")
            return ("image/webp", ".webp");
        return (null, null);
    }
}
