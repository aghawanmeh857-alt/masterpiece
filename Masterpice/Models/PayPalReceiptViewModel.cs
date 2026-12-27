namespace Masterpice.Models;

public sealed record PayPalReceiptViewModel(int OrderId, bool Confirmed, bool Cancelled);
