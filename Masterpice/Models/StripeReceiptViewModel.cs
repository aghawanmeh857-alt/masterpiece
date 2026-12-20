namespace Masterpice.Models;

public sealed record StripeReceiptViewModel(int OrderId, bool Confirmed, bool Cancelled, string Gateway = "Stripe");
