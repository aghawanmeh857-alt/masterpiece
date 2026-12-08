using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Masterpice.Models;

namespace Masterpice;

public sealed class StripeSandbox(HttpClient client, IConfiguration config, IWebHostEnvironment environment)
{
    public const string Method = "Stripe Sandbox";
    public const string Pending = "StripePending";
    public const string Paid = "StripePaid";
    public const string Expired = "StripeExpired";
    private readonly string? key = config["Stripe:SecretKey"];
    private readonly string? signingSecret = config["Stripe:WebhookSecret"];

    public bool Enabled => key?.StartsWith("sk_test_", StringComparison.Ordinal) == true;

    public async Task<StripeSession> Create(Order order, string pathBase, CancellationToken cancellation)
    {
        var origin = new Uri(config["Stripe:SiteUrl"] ?? "https://localhost:7217");
        if (origin.Scheme != "https" && !(environment.IsDevelopment() && origin.IsLoopback && origin.Scheme == "http"))
            throw new InvalidOperationException("Stripe:SiteUrl must be an HTTPS URL.");
        var receipt = new Uri(origin, $"{pathBase}/checkout/stripe/receipt/{order.Id}").AbsoluteUri;
        var fields = new Dictionary<string, string>
        {
            ["mode"] = "payment",
            ["payment_method_types[0]"] = "card",
            ["adaptive_pricing[enabled]"] = "false",
            ["client_reference_id"] = order.Id.ToString(CultureInfo.InvariantCulture),
            ["success_url"] = receipt,
            ["cancel_url"] = receipt + "?cancelled=true"
        };
        var index = 0;
        foreach (var item in order.Items.OrderBy(row => row.Id))
        {
            if (item.Price <= 0) continue;
            var prefix = $"line_items[{index++}]";
            fields[prefix + "[quantity]"] = "1";
            fields[prefix + "[price_data][currency]"] = "usd";
            fields[prefix + "[price_data][unit_amount]"] = Cents(item.Price!.Value).ToString(CultureInfo.InvariantCulture);
            var title = item.Title ?? "Saei";
            fields[prefix + "[price_data][product_data][name]"] = title.Length > 120 ? title[..120] : title;
        }
        using var request = new HttpRequestMessage(HttpMethod.Post, Api("v1/checkout/sessions"));
        request.Headers.Add("Idempotency-Key", $"saei-test-v1-{order.Id}-{order.CreatedAt!.Value.Ticks}");
        request.Content = new FormUrlEncodedContent(fields);
        return await Send(request, cancellation);
    }

    public async Task<StripeSession> Read(string sessionId, CancellationToken cancellation)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            Api("v1/checkout/sessions/" + Uri.EscapeDataString(sessionId)));
        return await Send(request, cancellation);
    }

    public bool VerifySignature(string body, string header)
    {
        if (signingSecret?.StartsWith("whsec_", StringComparison.Ordinal) != true) return false;
        var parts = header.Split(',');
        var stamp = parts.FirstOrDefault(part => part.StartsWith("t=", StringComparison.Ordinal))?[2..];
        if (!long.TryParse(stamp, NumberStyles.None, CultureInfo.InvariantCulture, out var timestamp)) return false;
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (timestamp < now - 300 || timestamp > now + 300) return false;
        var expected = Convert.ToHexString(HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(signingSecret), Encoding.UTF8.GetBytes($"{stamp}.{body}")));
        return parts.Any(part => part.StartsWith("v1=", StringComparison.Ordinal) &&
            CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(expected),
                Encoding.ASCII.GetBytes(part[3..].ToUpperInvariant())));
    }

    public static long Cents(decimal amount) => decimal.ToInt64(amount * 100);

    private Uri Api(string path)
    {
        if (environment.IsDevelopment() &&
            Uri.TryCreate(config["Stripe:ApiBaseUrl"], UriKind.Absolute, out var local) &&
            local.IsLoopback && local.Scheme is "http" or "https")
            return new Uri(local, path);
        return new Uri("https://api.stripe.com/" + path);
    }

    private async Task<StripeSession> Send(HttpRequestMessage request, CancellationToken cancellation)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        using var response = await client.SendAsync(request, cancellation);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<StripeSession>(cancellation)
            ?? throw new System.Text.Json.JsonException("Missing Stripe Checkout Session.");
    }

    public sealed record StripeSession(
        string Id, string? Url, bool? Livemode, string? Status, string? Currency, string? Mode,
        [property: JsonPropertyName("payment_status")] string? PaymentStatus,
        [property: JsonPropertyName("amount_total")] long? AmountTotal,
        [property: JsonPropertyName("client_reference_id")] string? ClientReferenceId)
    {
        public bool Matches(Order order) => Livemode == false && Id.StartsWith("cs_test_", StringComparison.Ordinal) &&
            Mode == "payment" && Currency == "usd" && AmountTotal == Cents(order.TotalAmount!.Value) &&
            ClientReferenceId == order.Id.ToString(CultureInfo.InvariantCulture);
    }
}
