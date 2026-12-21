using GaonBazaar.Api.Models;

namespace GaonBazaar.Api.Services;

/// <summary>The one place that decides which order status changes are allowed, and by whom.</summary>
public static class OrderRules
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Next = new()
    {
        [OrderStatus.Placed] = new[] { OrderStatus.Accepted, OrderStatus.Rejected, OrderStatus.Cancelled },
        [OrderStatus.Accepted] = new[] { OrderStatus.Preparing, OrderStatus.Cancelled },
        [OrderStatus.Preparing] = new[] { OrderStatus.Ready },
        [OrderStatus.Ready] = new[] { OrderStatus.RiderAssigned, OrderStatus.Collected },
        [OrderStatus.RiderAssigned] = new[] { OrderStatus.PickedUp },
        [OrderStatus.PickedUp] = new[] { OrderStatus.Delivered },
    };

    /// <summary>Is this move in the allowed sequence for this order type?</summary>
    public static bool CanMove(OrderStatus from, OrderStatus to, OrderType type)
    {
        if (!Next.TryGetValue(from, out var allowed) || !allowed.Contains(to)) return false;
        // Pickup orders are collected by the customer, delivery orders go to a rider.
        if (to == OrderStatus.Collected && type != OrderType.Pickup) return false;
        if (to == OrderStatus.RiderAssigned && type != OrderType.Delivery) return false;
        return true;
    }

    /// <summary>Is this role allowed to make this move?</summary>
    public static bool RoleMayDo(UserRole role, OrderStatus from, OrderStatus to) => role switch
    {
        UserRole.Admin => true,
        UserRole.ShopOwner => to is OrderStatus.Accepted or OrderStatus.Rejected
            or OrderStatus.Preparing or OrderStatus.Ready or OrderStatus.Collected,
        UserRole.Rider => to is OrderStatus.RiderAssigned or OrderStatus.PickedUp or OrderStatus.Delivered,
        UserRole.Customer => to == OrderStatus.Cancelled && from == OrderStatus.Placed,
        _ => false
    };
}
