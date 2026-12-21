using System.Security.Claims;
using GaonBazaar.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace GaonBazaar.Api.Hubs;

/// <summary>
/// Live updates. Groups: "order-{id}" (customer, shop, rider of that order),
/// "shop-{id}" (new orders for that shop) and "riders" (deliveries ready to take).
/// </summary>
[Authorize]
public class OrderHub(AppDb db) : Hub
{
    private int UserId => int.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public override async Task OnConnectedAsync()
    {
        if (Context.User!.IsInRole("Rider"))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "riders");
            await Groups.AddToGroupAsync(Context.ConnectionId, $"rider-{UserId}");
        }
        await base.OnConnectedAsync();
    }

    public async Task JoinOrder(long orderId)
    {
        var order = await db.Orders.FindAsync(orderId) ?? throw new HubException("Order not found");
        var shop = await db.Shops.FindAsync(order.ShopId);
        var allowed = order.CustomerId == UserId
                      || order.RiderId == UserId
                      || shop?.OwnerUserId == UserId
                      || Context.User!.IsInRole("Admin");
        if (!allowed) throw new HubException("Not allowed");
        await Groups.AddToGroupAsync(Context.ConnectionId, $"order-{orderId}");
    }

    public async Task JoinShop(int shopId)
    {
        var shop = await db.Shops.FindAsync(shopId) ?? throw new HubException("Shop not found");
        if (shop.OwnerUserId != UserId && !Context.User!.IsInRole("Admin"))
            throw new HubException("Not allowed");
        await Groups.AddToGroupAsync(Context.ConnectionId, $"shop-{shopId}");
    }
}
