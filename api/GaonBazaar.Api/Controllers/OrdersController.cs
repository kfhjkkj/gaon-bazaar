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

[ApiController]
[Route("api")]
[Authorize]
public class OrdersController(
    AppDb db,
    IHubContext<OrderHub> hub,
    IConfiguration cfg,
    IPaymentService payments,
    RiderDispatchService riderDispatch,
    IPushNotifications push) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public record OrderLine(int MenuItemId, int Quantity, int? Size = null, decimal? ExpectedUnitPrice = null);
    public record CreateOrderRequest(int ShopId, OrderType OrderType, PaymentMethod PaymentMethod,
        string? DeliveryAddress, decimal? DeliveryLatitude, decimal? DeliveryLongitude,
        string? Note, bool BagRequested, bool CutleryRequested, List<OrderLine> Items);
    public record StatusRequest(OrderStatus Status);
    public record RiderFeedbackRequest(byte Rating, string? Comment);

    // ---- Customer: place an order ---------------------------------------------------------

    [Authorize(Roles = "Customer")]
    [HttpPost("orders")]
    public async Task<IActionResult> Create(CreateOrderRequest req)
    {
        if (req.Items is null || req.Items.Count == 0)
            return BadRequest(ApiError.Of("EMPTY_ORDER", "Add at least one item"));
        if (req.Items.Any(i => i.Quantity < 1 || i.Quantity > 20))
            return BadRequest(ApiError.Of("BAD_QUANTITY", "Quantity must be between 1 and 20"));

        var shop = await db.Shops.FindAsync(req.ShopId);
        if (shop is null || !shop.IsActive) return NotFound(ApiError.Of("SHOP_NOT_FOUND", "Shop not found"));
        if (!shop.IsOpen) return BadRequest(ApiError.Of("SHOP_CLOSED", "This shop is closed right now"));
        if (req.OrderType == OrderType.Delivery && string.IsNullOrWhiteSpace(req.DeliveryAddress))
            return BadRequest(ApiError.Of("ADDRESS_REQUIRED", "Delivery address is required"));
        if (req.OrderType == OrderType.Delivery
            && (req.DeliveryLatitude.HasValue != req.DeliveryLongitude.HasValue
                || req.DeliveryLatitude is < -90 or > 90
                || req.DeliveryLongitude is < -180 or > 180))
            return BadRequest(ApiError.Of("LOCATION_INVALID", "Provide a valid delivery map location"));
        if (req.BagRequested && shop.Kind != ShopKind.Grocery)
            return BadRequest(ApiError.Of("BAG_NOT_AVAILABLE", "Bags are available only for grocery orders"));
        if (req.CutleryRequested && shop.Kind != ShopKind.Restaurant)
            return BadRequest(ApiError.Of("CUTLERY_NOT_AVAILABLE", "Cutlery is available only for food orders"));

        // Merge duplicate lines (same item and pack size), then load items from the DB: prices always come from the server.
        var wanted = req.Items.GroupBy(i => (i.MenuItemId, i.Size)).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
        var ids = wanted.Keys.Select(k => k.MenuItemId).Distinct().ToList();
        var menu = await db.MenuItems.Where(m => m.ShopId == shop.Id && ids.Contains(m.Id)).ToDictionaryAsync(m => m.Id);
        if (menu.Count != ids.Count) return BadRequest(ApiError.Of("ITEMS_NOT_IN_SHOP", "Some items are not in this shop's menu"));

        var order = new Order
        {
            CustomerId = UserId,
            ShopId = shop.Id,
            OrderType = req.OrderType,
            PaymentMethod = req.PaymentMethod,
            DeliveryAddress = req.OrderType == OrderType.Delivery ? req.DeliveryAddress?.Trim() : null,
            DeliveryLatitude = req.OrderType == OrderType.Delivery ? req.DeliveryLatitude : null,
            DeliveryLongitude = req.OrderType == OrderType.Delivery ? req.DeliveryLongitude : null,
            Note = req.Note?.Trim(),
        };

        foreach (var ((menuItemId, size), qty) in wanted)
        {
            var m = menu[menuItemId];
            var displayName = string.IsNullOrWhiteSpace(m.Brand) ? m.Name : $"{m.Brand} {m.Name}";
            if (!m.IsAvailable) return BadRequest(ApiError.Of("ITEM_SOLD_OUT", $"{m.Name} is sold out", new { name = m.Name }));

            if (m.PackUnit is not null)
            {
                // Sold in packs: price is per kg or per litre, the customer picks one of the sizes this item offers.
                // Stock is not counted for these items.
                if (!PackRules.IsOffered(m, size)) return BadRequest(ApiError.Of("BAD_PACK_SIZE", "Choose a valid pack size"));
                var packPrice = PackRules.PackPrice(m.Price, size!.Value);
                var packPriceError = ExpectedPriceError(req, menuItemId, size, packPrice, m.Name);
                if (packPriceError is not null) return BadRequest(packPriceError);
                order.Items.Add(new OrderItem
                {
                    MenuItemId = m.Id, Name = $"{displayName} ({PackRules.Label(size!.Value, m.PackUnit.Value)})",
                    UnitPrice = packPrice, Quantity = qty, PhotoUrl = m.PhotoUrl
                });
                continue;
            }

            var priceError = ExpectedPriceError(req, menuItemId, size, m.Price, m.Name);
            if (priceError is not null) return BadRequest(priceError);
            if (m.StockCount is not null)
            {
                if (m.StockCount < qty) return BadRequest(ApiError.Of("ITEM_LOW_STOCK", $"Only {m.StockCount} of {m.Name} left", new { name = m.Name, left = m.StockCount }));
                m.StockCount -= qty;
                if (m.StockCount == 0) m.IsAvailable = false;
            }
            order.Items.Add(new OrderItem
            {
                MenuItemId = m.Id, Name = displayName, UnitPrice = m.Price, Quantity = qty,
                PhotoUrl = m.PhotoUrl, StockReserved = m.StockCount is not null
            });
        }

        order.ItemsTotal = order.Items.Sum(i => i.UnitPrice * i.Quantity);
        // Delivery is free when the items add up to "Delivery:FreeAbove" or more (₹99).
        order.DeliveryFee = req.OrderType == OrderType.Delivery && order.ItemsTotal < cfg.GetValue<decimal>("Delivery:FreeAbove")
            ? cfg.GetValue<decimal>("Delivery:Fee")
            : 0m;
        if (req.OrderType == OrderType.Delivery && shop.Latitude.HasValue && shop.Longitude.HasValue
            && req.DeliveryLatitude.HasValue && req.DeliveryLongitude.HasValue)
        {
            var oneWayKm = HaversineKm(
                (double)shop.Latitude.Value, (double)shop.Longitude.Value,
                (double)req.DeliveryLatitude.Value, (double)req.DeliveryLongitude.Value);
            order.DeliveryDistanceKm = (decimal)Math.Round(oneWayKm, 2);
            var roundTripKm = Math.Ceiling(oneWayKm * 2);
            order.RiderFee = (decimal)roundTripKm * 10m;
        }
        var settings = await db.PlatformSettings.FindAsync(1) ?? new PlatformSettings();
        if (req.PaymentMethod == PaymentMethod.Upi && !settings.UpiEnabled)
            return BadRequest(ApiError.Of("UPI_DISABLED", "UPI payment is not enabled"));
        order.PlatformFee = settings.PlatformFee;
        order.BagRequested = req.BagRequested;
        order.BagFee = req.BagRequested ? settings.BagFee : 0m;
        order.CutleryRequested = req.CutleryRequested;
        order.CommissionPct = shop.Kind == ShopKind.Restaurant ? settings.FoodCommissionPct : 0m;
        order.CommissionAmount = Math.Round(order.ItemsTotal * order.CommissionPct / 100m, 2);
        order.GrandTotal = order.ItemsTotal + order.DeliveryFee + order.PlatformFee + order.BagFee;

        db.Orders.Add(order);
        await db.SaveChangesAsync();
        db.OrderStatusHistory.Add(new OrderStatusHistory { OrderId = order.Id, Status = OrderStatus.Placed, ChangedBy = UserId });
        db.RevenueLedger.Add(new RevenueLedger { OrderId = order.Id, Category = "PlatformFee", Amount = order.PlatformFee });
        if (order.BagFee > 0)
            db.RevenueLedger.Add(new RevenueLedger { OrderId = order.Id, Category = "BagFee", Amount = order.BagFee });
        if (order.CommissionAmount > 0)
            db.RevenueLedger.Add(new RevenueLedger { OrderId = order.Id, Category = "FoodCommission", Amount = order.CommissionAmount });

        var intent = await payments.CreateIntentAsync(order.Id, order.GrandTotal, order.PaymentMethod);
        db.Payments.Add(new Payment
        {
            OrderId = order.Id,
            Provider = intent.Provider,
            ProviderOrderId = intent.ProviderOrderId,
            Amount = order.GrandTotal,
            Status = intent.Status
        });
        await db.SaveChangesAsync();

        await hub.Clients.Group($"shop-{shop.Id}").SendAsync("NewOrder", new { orderId = order.Id });
        await push.SendToUsersAsync(
            [shop.OwnerUserId],
            "New order",
            $"Order #{order.Id} · ₹{order.GrandTotal:0.00}",
            new Dictionary<string, string> { ["type"] = "new_order", ["orderId"] = order.Id.ToString() });
        return Ok(new
        {
            order.Id,
            order.GrandTotal,
            status = order.Status.ToString(),
            paymentStatus = order.PaymentStatus.ToString(),
            upiUri = intent.UpiUri,
            merchantVpa = intent.MerchantVpa,
            provider = intent.Provider,
            providerOrderId = intent.ProviderOrderId
        });
    }

    [Authorize(Roles = "Customer")]
    [HttpGet("orders/mine")]
    public async Task<IActionResult> Mine()
    {
        var uid = UserId;
        var orders = await db.Orders.Where(o => o.CustomerId == uid)
            .OrderByDescending(o => o.CreatedAt).Take(50)
            .Select(o => new { o.Id, o.ShopId, OrderType = o.OrderType.ToString(), Status = o.Status.ToString(),
                o.GrandTotal, o.CreatedAt })
            .ToListAsync();
        return Ok(orders);
    }

    [HttpGet("orders/{id:long}")]
    public async Task<IActionResult> Get(long id)
    {
        var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();
        var shop = await db.Shops.FindAsync(order.ShopId);
        var allowed = order.CustomerId == UserId || order.RiderId == UserId
                      || shop?.OwnerUserId == UserId || User.IsInRole("Admin");
        if (!allowed) return Forbid();
        var hasRiderFeedback = order.CustomerId == UserId
            && await db.RiderFeedback.AnyAsync(feedback => feedback.OrderId == order.Id);
        var riderLocation = order.RiderId.HasValue
            ? await db.RiderLocations.FirstOrDefaultAsync(location =>
                location.RiderId == order.RiderId.Value && location.IsOnline)
            : null;
        return Ok(new
        {
            order.Id, Status = order.Status.ToString(), OrderType = order.OrderType.ToString(),
            PaymentMethod = order.PaymentMethod.ToString(), PaymentStatus = order.PaymentStatus.ToString(),
            order.ItemsTotal, order.DeliveryFee, order.PlatformFee, order.BagFee, order.BagRequested,
            order.CutleryRequested, order.GrandTotal,
            hasRiderFeedback,
            order.DeliveryAddress, order.DeliveryLatitude, order.DeliveryLongitude, order.Note, order.CreatedAt,
            RiderLocation = riderLocation is null ? null : new
            {
                riderLocation.Latitude, riderLocation.Longitude, riderLocation.UpdatedAt
            },
            Items = order.Items.Select(i => new { i.Name, i.UnitPrice, i.Quantity, i.PhotoUrl }),
            Shop = shop is null ? null : new { shop.Id, shop.Name, shop.AddressText, shop.Latitude, shop.Longitude }
        });
    }

    [Authorize(Roles = "Customer")]
    [HttpPost("orders/{id:long}/rider-feedback")]
    public async Task<IActionResult> SubmitRiderFeedback(long id, RiderFeedbackRequest req)
    {
        if (req.Rating is < 1 or > 5)
            return BadRequest(ApiError.Of("RIDER_RATING_INVALID", "Rating must be between 1 and 5"));
        if (req.Comment?.Length > 500)
            return BadRequest(ApiError.Of("RIDER_FEEDBACK_TOO_LONG", "Feedback must be 500 characters or fewer"));

        var order = await db.Orders.FindAsync(id);
        if (order is null) return NotFound();
        if (order.CustomerId != UserId) return Forbid();
        if (order.Status != OrderStatus.Delivered || order.RiderId is null)
            return Conflict(ApiError.Of("RIDER_FEEDBACK_NOT_READY", "Feedback is available after a rider delivers the order"));
        if (await db.RiderFeedback.AnyAsync(feedback => feedback.OrderId == order.Id))
            return Conflict(ApiError.Of("RIDER_FEEDBACK_EXISTS", "Feedback has already been submitted"));

        db.RiderFeedback.Add(new RiderFeedback
        {
            OrderId = order.Id,
            CustomerId = UserId,
            RiderId = order.RiderId.Value,
            Rating = req.Rating,
            Comment = req.Comment?.Trim()
        });
        await db.SaveChangesAsync();
        return Ok(new { orderId = order.Id, submitted = true });
    }

    // Development-only UPI confirmation. Production uses a PSP webhook to mark an order paid.
    [Authorize(Roles = "Customer")]
    [HttpPost("orders/{id:long}/demo/confirm-upi")]
    public async Task<IActionResult> ConfirmDemoUpi(long id)
    {
        if (!cfg.GetValue<bool>("Demo:UseInMemoryDatabase") || !HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment())
            return NotFound();

        var order = await db.Orders.FindAsync(id);
        if (order is null) return NotFound();
        if (order.CustomerId != UserId) return Forbid();
        if (order.PaymentMethod != PaymentMethod.Upi) return BadRequest(ApiError.Of("NOT_UPI", "This order is not a UPI order"));

        order.PaymentStatus = PaymentStatus.Paid;
        var payment = await db.Payments.FirstOrDefaultAsync(p => p.OrderId == order.Id);
        if (payment is not null)
        {
            payment.Status = PaymentStatus.Paid;
            payment.ProviderPaymentId = $"demo-payment-{order.Id}";
        }
        await db.SaveChangesAsync();
        return Ok(new { orderId = order.Id, paymentStatus = "Paid" });
    }

    // ---- Shop owner: see and work on orders -------------------------------------------------

    [Authorize(Roles = "ShopOwner,Admin")]
    [HttpGet("shops/{shopId:int}/orders")]
    public async Task<IActionResult> ShopOrders(int shopId)
    {
        var shop = await db.Shops.FindAsync(shopId);
        if (shop is null) return NotFound();
        if (shop.OwnerUserId != UserId && !User.IsInRole("Admin")) return Forbid();

        var active = new[] { OrderStatus.Placed, OrderStatus.Accepted, OrderStatus.Preparing, OrderStatus.Ready };
        var orders = await db.Orders.Include(o => o.Items)
            .Where(o => o.ShopId == shopId && active.Contains(o.Status))
            .OrderBy(o => o.CreatedAt)
            .ToListAsync();
        return Ok(orders.Select(o => new
        {
            o.Id, Status = o.Status.ToString(), OrderType = o.OrderType.ToString(), o.GrandTotal, o.Note, o.CreatedAt,
            o.CommissionPct, o.CommissionAmount, o.BagRequested, o.CutleryRequested,
            Items = o.Items.Select(i => new { i.Name, i.Quantity })
        }));
    }

    // ---- Status changes (shop, rider, customer, admin) -------------------------------------

    [HttpPut("orders/{id:long}/status")]
    public async Task<IActionResult> UpdateStatus(long id, StatusRequest req)
    {
        var order = await db.Orders.FindAsync(id);
        if (order is null) return NotFound();

        var role = Enum.Parse<UserRole>(User.FindFirstValue(ClaimTypes.Role)!);
        var uid = UserId;
        var shop = await db.Shops.FindAsync(order.ShopId);

        var involved = role switch
        {
            UserRole.Admin => true,
            UserRole.Customer => order.CustomerId == uid,
            UserRole.ShopOwner => shop?.OwnerUserId == uid,
            UserRole.Rider => order.RiderId == uid
                              || (order.Status == OrderStatus.Ready && req.Status == OrderStatus.RiderAssigned),
            _ => false
        };
        if (!involved) return Forbid();
        if (!OrderRules.RoleMayDo(role, order.Status, req.Status)) return Forbid();
        if (!OrderRules.CanMove(order.Status, req.Status, order.OrderType))
            return BadRequest(ApiError.Of("BAD_TRANSITION", $"Cannot move order from {order.Status} to {req.Status}"));

        if (req.Status is OrderStatus.Rejected or OrderStatus.Cancelled)
            await RestoreReservedStockAsync(order.Id);

        if (req.Status == OrderStatus.RiderAssigned)
        {
            if (order.RiderId is not null) return Conflict(ApiError.Of("RIDER_TAKEN", "Another rider already took this delivery"));
            if (role == UserRole.Rider)
            {
                var offer = await db.RiderDeliveryOffers.FirstOrDefaultAsync(
                    item => item.OrderId == order.Id && item.RiderId == uid && item.Status == RiderOfferStatus.Pending);
                if (offer is null) return Forbid();
                offer.Status = RiderOfferStatus.Accepted;
                offer.RespondedAt = DateTimeOffset.UtcNow;
            }
            order.RiderId = uid;
        }

        order.Status = req.Status;
        order.UpdatedAt = DateTimeOffset.UtcNow;
        db.OrderStatusHistory.Add(new OrderStatusHistory { OrderId = order.Id, Status = req.Status, ChangedBy = uid });
        await db.SaveChangesAsync();

        var payload = new { orderId = order.Id, status = req.Status.ToString() };
        await hub.Clients.Groups($"order-{order.Id}", $"shop-{order.ShopId}").SendAsync("OrderStatusChanged", payload);
        if (req.Status == OrderStatus.Ready && order.OrderType == OrderType.Delivery)
            await riderDispatch.OfferNextAsync(order);
        if (req.Status == OrderStatus.RiderAssigned)
        {
            await hub.Clients.Group("riders").SendAsync("DeliveryTaken", new { orderId = order.Id });
            if (shop is not null)
                await push.SendToUsersAsync(
                    [order.CustomerId, shop.OwnerUserId],
                    "Rider accepted your delivery",
                    $"A rider is taking order #{order.Id}.",
                    new Dictionary<string, string> { ["type"] = "rider_assigned", ["orderId"] = order.Id.ToString() });
        }

        return Ok(payload);
    }

    private static object? ExpectedPriceError(
        CreateOrderRequest request, int menuItemId, int? size, decimal currentPrice, string itemName)
    {
        var priceChanged = request.Items.Any(line =>
            line.MenuItemId == menuItemId && line.Size == size
            && line.ExpectedUnitPrice is not null && line.ExpectedUnitPrice != currentPrice);
        return priceChanged
            ? ApiError.Of(
                "PRICE_CHANGED",
                $"The price for {itemName} has changed",
                new { name = itemName, price = currentPrice })
            : null;
    }

    private async Task RestoreReservedStockAsync(long orderId)
    {
        var lines = await db.OrderItems.Where(item => item.OrderId == orderId && item.StockReserved).ToListAsync();
        foreach (var line in lines)
        {
            var menuItem = await db.MenuItems.FindAsync(line.MenuItemId);
            if (menuItem?.StockCount is not null)
            {
                menuItem.StockCount += line.Quantity;
                menuItem.IsAvailable = menuItem.StockCount > 0;
            }
        }
    }

    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double earthRadiusKm = 6371d;
        double rad(double degrees) => degrees * Math.PI / 180d;
        var dLat = rad(lat2 - lat1);
        var dLon = rad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
              + Math.Cos(rad(lat1)) * Math.Cos(rad(lat2))
              * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return earthRadiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}
