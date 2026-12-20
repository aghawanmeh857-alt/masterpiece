using Masterpice.Data;
using Masterpice.Models;
using Microsoft.EntityFrameworkCore;
using static Masterpice.PayPalSandbox;

namespace Masterpice;

public sealed class PayPalConfirmation(PayPalSandbox paypal, CheckoutFulfillment fulfillment)
{
    public async Task<bool> Complete(Payment payment, CancellationToken cancellation)
    {
        if (payment.PaymentMethod != Method) return false;
        if (payment.Status == Paid) return true;
        if (payment.Status != Pending || string.IsNullOrWhiteSpace(payment.TransactionReference)) return false;
        var order = await paypal.Read(payment.TransactionReference, cancellation);
        if (!Matches(order, payment)) return false;
        if (Text(order, "status") == "APPROVED")
        {
            await paypal.Capture(payment.TransactionReference, cancellation);
            order = await paypal.Read(payment.TransactionReference, cancellation);
        }
        return Captured(order, payment) && await fulfillment.Confirm(payment, Pending, Paid, cancellation);
    }
}

// Localhost cannot receive PayPal callbacks. Recover pending purchases after a closed tab or restart.
public sealed class PayPalRecovery(IServiceScopeFactory scopes, IConfiguration config,
    ILogger<PayPalRecovery> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        if (string.IsNullOrWhiteSpace(config["PayPal:ClientId"]) ||
            string.IsNullOrWhiteSpace(config["PayPal:ClientSecret"])) return;

        var cursor = 0;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(20));
        while (!stop.IsCancellationRequested)
        {
            try
            {
                if (!await timer.WaitForNextTickAsync(stop)) break;

                using var batch = scopes.CreateScope();
                var db = batch.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var since = DateTime.UtcNow.AddDays(-3);
                var payments = await db.Payments.AsNoTracking().Include(p => p.Order)
                    .Where(p => p.Id > cursor && p.PaymentMethod == Method && p.Status == Pending &&
                        p.TransactionReference != null && p.Order.CreatedAt >= since)
                    .OrderBy(p => p.Id).Take(10).ToListAsync(stop);
                cursor = payments.Count == 10 ? payments[^1].Id : 0;
                foreach (var payment in payments)
                {
                    try
                    {
                        using var scope = scopes.CreateScope();
                        await scope.ServiceProvider.GetRequiredService<PayPalConfirmation>().Complete(payment, stop);
                    }
                    catch (Exception ex) when (!stop.IsCancellationRequested)
                    {
                        logger.LogWarning(ex, "PayPal reconciliation failed for order {OrderId}", payment.OrderId);
                    }
                }
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex) when (!stop.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Could not load pending PayPal orders");
            }
        }
    }
}

