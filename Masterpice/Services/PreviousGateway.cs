namespace Masterpice;

// Read-only labels for purchases confirmed before the PayPal migration.
internal static class PreviousGateway
{
    public const string Name = "Stripe Sandbox";
    public const string Confirmed = "StripePaid";
}
