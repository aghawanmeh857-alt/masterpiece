using Masterpice.Models;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

public sealed record SandboxPaymentSummary(int PaidItems, decimal Total)
{
    public static async Task<SandboxPaymentSummary> ReadAsync(IQueryable<OrderItem> authorizedItems, CancellationToken cancellation)
    {
        // A whole-order confirmation covers only the recorded prices of its item lines.
        return await authorizedItems.AsNoTracking().Where(item => item.Price > 0 &&
            item.Order.TotalAmount == item.Order.Items.Sum(line => line.Price ?? 0) &&
            item.Order.Payments.Any(payment => payment.Amount == item.Order.TotalAmount &&
                ((payment.PaymentMethod == PayPalSandbox.Method && payment.Status == PayPalSandbox.Paid) ||
                 (payment.PaymentMethod == PreviousGateway.Name && payment.Status == PreviousGateway.Confirmed) ||
                 (payment.PaymentMethod == "CliQ Sandbox" && payment.Status == "SandboxConfirmed"))))
            .GroupBy(_ => 1)
            .Select(group => new SandboxPaymentSummary(group.Count(), group.Sum(item => item.Price ?? 0)))
            .SingleOrDefaultAsync(cancellation) ?? new SandboxPaymentSummary(0, 0);
    }
}

