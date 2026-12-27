using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Masterpice.Models;

namespace Masterpice;

public sealed class PayPalSandbox(HttpClient client, IConfiguration config, IWebHostEnvironment environment)
{
    public const string Method = "PayPal Sandbox";
    public const string Pending = "PayPalPending";
    public const string Paid = "PayPalPaid";
    public const string Expired = "PayPalExpired";
    public string? ClientId => config["PayPal:ClientId"];
    public bool Enabled => !string.IsNullOrWhiteSpace(config["PayPal:ClientId"]) &&
        !string.IsNullOrWhiteSpace(config["PayPal:ClientSecret"]);

    public Task<JsonElement> Create(Order order, string pathBase, CancellationToken cancellation)
    {
        var origin = new Uri(config["PayPal:SiteUrl"] ?? "https://localhost:7217");
        if (origin.Scheme != "https" && !(environment.IsDevelopment() && origin.IsLoopback && origin.Scheme == "http"))
            throw new InvalidOperationException("PayPal:SiteUrl must be an HTTPS URL.");
        var receipt = new Uri(origin, $"{pathBase}/checkout/paypal/receipt/{order.Id}").AbsoluteUri;
        var fields = new
        {
            intent = "CAPTURE",
            purchase_units = new[]
            {
                new
                {
                    reference_id = order.Id.ToString(CultureInfo.InvariantCulture),
                    amount = new { currency_code = "USD", value = order.TotalAmount!.Value.ToString("0.00", CultureInfo.InvariantCulture) }
                }
            },
            payment_source = new
            {
                paypal = new
                {
                    experience_context = new { return_url = receipt, cancel_url = receipt + "?cancelled=true",
                        user_action = "PAY_NOW", shipping_preference = "NO_SHIPPING" }
                }
            }
        };
        return Send(HttpMethod.Post, "v2/checkout/orders", fields, $"saei-create-{order.Id}-{order.CreatedAt!.Value.Ticks}", cancellation);
    }

    public async Task<bool> VerifyWebhook(IHeaderDictionary headers, JsonElement payload, CancellationToken cancellation)
    {
        var webhookId = config["PayPal:WebhookId"];
        if (string.IsNullOrWhiteSpace(webhookId)) return false;
        string[] required = ["PAYPAL-AUTH-ALGO", "PAYPAL-CERT-URL", "PAYPAL-TRANSMISSION-ID",
            "PAYPAL-TRANSMISSION-SIG", "PAYPAL-TRANSMISSION-TIME"];
        if (required.Any(key => headers[key].Count != 1 || string.IsNullOrWhiteSpace(headers[key]))) return false;
        var result = await Send(HttpMethod.Post, "v1/notifications/verify-webhook-signature", new
        {
            auth_algo = headers["PAYPAL-AUTH-ALGO"].ToString(),
            cert_url = headers["PAYPAL-CERT-URL"].ToString(),
            transmission_id = headers["PAYPAL-TRANSMISSION-ID"].ToString(),
            transmission_sig = headers["PAYPAL-TRANSMISSION-SIG"].ToString(),
            transmission_time = headers["PAYPAL-TRANSMISSION-TIME"].ToString(),
            webhook_id = webhookId,
            webhook_event = payload
        }, null, cancellation);
        return Text(result, "verification_status") == "SUCCESS";
    }

    public Task<JsonElement> Read(string id, CancellationToken cancellation) =>
        Send(HttpMethod.Get, "v2/checkout/orders/" + Uri.EscapeDataString(id), null, null, cancellation);

    public Task<JsonElement> Capture(string id, CancellationToken cancellation) =>
        Send(HttpMethod.Post, $"v2/checkout/orders/{Uri.EscapeDataString(id)}/capture",
            new { }, "saei-capture-" + id, cancellation);

    public static string? Text(JsonElement value, string property) =>
        value.TryGetProperty(property, out var item) && item.ValueKind == JsonValueKind.String ? item.GetString() : null;

    public static bool Matches(JsonElement order, Payment payment)
    {
        if (Text(order, "id") != payment.TransactionReference || Text(order, "intent") != "CAPTURE" ||
            !order.TryGetProperty("purchase_units", out var units) || units.GetArrayLength() != 1) return false;
        var unit = units[0];
        return Text(unit, "reference_id") == payment.OrderId.ToString(CultureInfo.InvariantCulture) &&
            unit.TryGetProperty("amount", out var amount) && MatchesAmount(amount, payment);
    }

    public static bool Captured(JsonElement order, Payment payment)
    {
        if (!Matches(order, payment) || Text(order, "status") != "COMPLETED") return false;
        var unit = order.GetProperty("purchase_units")[0];
        if (!unit.TryGetProperty("payments", out var payments) ||
            !payments.TryGetProperty("captures", out var captures) || captures.GetArrayLength() != 1) return false;
        var capture = captures[0];
        return Text(capture, "status") == "COMPLETED" && capture.TryGetProperty("amount", out var amount) &&
            MatchesAmount(amount, payment);
    }

    private static bool MatchesAmount(JsonElement amount, Payment payment) =>
        Text(amount, "currency_code") == "USD" &&
        decimal.TryParse(Text(amount, "value"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) &&
        value == payment.Amount && value == payment.Order.TotalAmount;

    public static string? CheckoutUrl(JsonElement order)
    {
        if (!order.TryGetProperty("links", out var links)) return null;
        foreach (var link in links.EnumerateArray())
        {
            if (Text(link, "rel") is not ("approve" or "payer-action")) continue;
            var url = Text(link, "href");
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https" &&
                uri.Host == "www.sandbox.paypal.com" && uri.IsDefaultPort && uri.UserInfo.Length == 0) return url;
        }
        return null;
    }

    private async Task<JsonElement> Send(HttpMethod method, string path, object? body, string? operation,
        CancellationToken cancellation)
    {
        using var tokenRequest = new HttpRequestMessage(HttpMethod.Post, Api("v1/oauth2/token"));
        tokenRequest.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(
            Encoding.UTF8.GetBytes($"{config["PayPal:ClientId"]}:{config["PayPal:ClientSecret"]}")));
        tokenRequest.Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" });
        using var tokenResponse = await client.SendAsync(tokenRequest, cancellation);
        tokenResponse.EnsureSuccessStatusCode();
        var token = await tokenResponse.Content.ReadFromJsonAsync<JsonElement>(cancellation);
        using var request = new HttpRequestMessage(method, Api(path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Text(token, "access_token") ??
            throw new JsonException("PayPal did not return an access token."));
        request.Headers.Add("Prefer", "return=representation");
        if (operation != null) request.Headers.Add("PayPal-Request-Id", operation);
        if (body != null) request.Content = JsonContent.Create(body);
        using var response = await client.SendAsync(request, cancellation);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>(cancellation);
    }

    private Uri Api(string path)
    {
        if (environment.IsDevelopment() && Uri.TryCreate(config["PayPal:ApiBaseUrl"], UriKind.Absolute, out var local) &&
            local.IsLoopback && local.Scheme is "http" or "https") return new Uri(local, path);
        return new Uri("https://api-m.sandbox.paypal.com/" + path);
    }
}
