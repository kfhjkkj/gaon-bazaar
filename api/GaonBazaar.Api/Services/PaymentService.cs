using GaonBazaar.Api.Models;
using GaonBazaar.Api.Data;

namespace GaonBazaar.Api.Services;

public interface IPaymentService
{
    Task<PaymentIntent> CreateIntentAsync(long orderId, decimal amount, PaymentMethod method);
}

public sealed record PaymentIntent(
    string Provider,
    string ProviderOrderId,
    string? UpiUri,
    string? MerchantVpa,
    PaymentStatus Status);

public sealed class DemoPaymentService(AppDb db) : IPaymentService
{
    public async Task<PaymentIntent> CreateIntentAsync(long orderId, decimal amount, PaymentMethod method)
    {
        if (method == PaymentMethod.Cash)
            return new PaymentIntent("Cash", $"cash-{orderId}", null, null, PaymentStatus.Pending);

        var settings = await db.PlatformSettings.FindAsync(1) ?? new PlatformSettings();
        var vpa = settings.MerchantVpa;
        var name = settings.MerchantName;
        var providerOrderId = $"upi-{orderId}-{Guid.NewGuid():N}";
        var uri = $"upi://pay?pa={Uri.EscapeDataString(vpa)}&pn={Uri.EscapeDataString(name)}&am={amount:0.00}&tn={Uri.EscapeDataString($"Gaon Bazaar order {orderId}")}&cu=INR";
        return new PaymentIntent("DemoUPI", providerOrderId, uri, vpa, PaymentStatus.Pending);
    }
}
