using System.Security.Claims;
using System.Text.Json;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Masterpice.PayPalSandbox;

namespace Masterpice.Controllers;

[Authorize(Policy = "SaeiMember")]
[Route("checkout/paypal")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PayPalCheckoutController(ApplicationDbContext db, CheckoutPricing pricing,
    PayPalSandbox paypal, PayPalConfirmation confirmation, StripeSandbox stripe) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost("quote")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(16384)]
    public async Task<IActionResult> Quote([FromBody] CheckoutRequest? request, CancellationToken cancellation)
    {
        if (!paypal.Enabled) return Unavailable();
        var order = await pricing.Price(UserId, request?.Items, cancellation);
        return IsValid(order) ? Json(new { amountUsd = order!.TotalAmount }) : Invalid();
    }

    [HttpPost("start")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(16384)]
    public async Task<IActionResult> Start([FromBody] CheckoutRequest? request, CancellationToken cancellation)
    {
        if (!paypal.Enabled) return Unavailable();
        var order = await pricing.Price(UserId, request?.Items, cancellation);
        if (!IsValid(order) || order!.TotalAmount != request!.AmountUsd) return Invalid();
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
            var key = "SaeiCheckout:" + UserId;
            var result = await db.Database.SqlQuery<int>($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = {key},
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 3000;
                SELECT @result AS Value;
                """).ToListAsync(cancellation);
            if (result[0] < 0) return StatusCode(503);
            var wanted = order.Items.Select(Key).ToHashSet();
            var previous = await db.Payments.Include(row => row.Order.Items)
                .Where(row => row.Order.UserId == UserId &&
                    (row.Status == Pending || row.Status == Paid || row.Status == StripeSandbox.Pending ||
                     row.Status == StripeSandbox.Paid ||
                     (row.PaymentMethod == "CliQ Sandbox" && row.Status == "SandboxConfirmed")))
                .OrderByDescending(row => row.Id).ToListAsync(cancellation);
            foreach (var prior in previous)
            {
                if (!prior.Order.Items.Where(row => row.Price > 0).Select(Key).Any(wanted.Contains)) continue;
                if (prior.Status != Pending && prior.Status != StripeSandbox.Pending)
                    return Conflict(new { error = "سبق دفع رسوم أحد العناصر المختارة." });
                if (prior.Status == StripeSandbox.Pending)
                {
                    if (!stripe.Enabled) return ExistingOrder();
                    var stripeSession = await stripe.Read(prior.TransactionReference!, cancellation);
                    if (stripeSession.Status != "expired" || stripeSession.Id != prior.TransactionReference ||
                        !stripeSession.Matches(prior.Order)) return ExistingOrder();
                    prior.Status = StripeSandbox.Expired;
                    prior.Order.Status = StripeSandbox.Expired;
                    continue;
                }
                var existing = await paypal.Read(prior.TransactionReference!, cancellation);
                if (!Matches(existing, prior)) return InvalidGatewayResponse();
                if (Text(existing, "status") == "VOIDED")
                {
                    prior.Status = Expired;
                    prior.Order.Status = Expired;
                    continue;
                }
                if (prior.Amount != order.TotalAmount || !wanted.SetEquals(prior.Order.Items.Select(Key))) return ExistingOrder();
                await db.SaveChangesAsync(cancellation);
                await transaction.CommitAsync(cancellation);
                return Session(prior, existing);
            }

            order.Status = Pending;
            var payment = new Payment { PaymentMethod = Method, Status = Pending, Amount = order.TotalAmount, Order = order };
            db.Payments.Add(payment);
            await db.SaveChangesAsync(cancellation);
            var session = await paypal.Create(order, Request.PathBase.Value ?? "", cancellation);
            payment.TransactionReference = Text(session, "id");
            if (string.IsNullOrWhiteSpace(payment.TransactionReference) || !Matches(session, payment) || CheckoutUrl(session) == null)
                return InvalidGatewayResponse();
            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
            return Session(payment, session);
        }
        catch (Exception error) when (GatewayFailure(error, cancellation)) { return InvalidGatewayResponse(); }
    }

    [HttpPost("verify/{orderId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(int orderId, CancellationToken cancellation)
    {
        if (!paypal.Enabled) return Unavailable();
        var payment = await Owned(orderId, cancellation);
        if (payment == null) return NotFound();
        try { return Json(new { orderId, confirmed = await confirmation.Complete(payment, cancellation) }); }
        catch (Exception error) when (GatewayFailure(error, cancellation)) { return InvalidGatewayResponse(); }
    }

    [HttpGet("receipt/{orderId:int}")]
    public async Task<IActionResult> Receipt(int orderId, bool cancelled, CancellationToken cancellation)
    {
        if (!paypal.Enabled) return Unavailable();
        var payment = await Owned(orderId, cancellation);
        if (payment == null) return NotFound();
        var confirmed = payment.Status == Paid;
        if (!confirmed && !cancelled)
        {
            try { confirmed = await confirmation.Complete(payment, cancellation); }
            catch (Exception error) when (GatewayFailure(error, cancellation)) { }
        }
        if (confirmed)
        {
            var purchases = await db.OrderItems.AsNoTracking()
                .Where(item => item.OrderId == orderId)
                .ToListAsync(cancellation);
            ViewData["Purchases"] = purchases;
        }
        return View("StripeReceipt", new StripeReceiptViewModel(orderId, confirmed, cancelled, "PayPal"));
    }

    private Task<Payment?> Owned(int id, CancellationToken cancellation) => db.Payments.AsNoTracking().Include(row => row.Order)
        .SingleOrDefaultAsync(row => row.OrderId == id && row.Order.UserId == UserId && row.PaymentMethod == Method, cancellation);

    [AllowAnonymous]
    [HttpPost("webhook")]
    [RequestSizeLimit(131072)]
    public async Task<IActionResult> Webhook([FromBody] JsonElement payload, CancellationToken cancellation)
    {
        if (payload.ValueKind != JsonValueKind.Object ||
            !payload.TryGetProperty("resource", out var resource) || resource.ValueKind != JsonValueKind.Object)
            return BadRequest();

        string? reference;
        switch (Text(payload, "event_type"))
        {
            case "CHECKOUT.ORDER.APPROVED":
                reference = Text(resource, "id");
                break;
            case "PAYMENT.CAPTURE.COMPLETED":
                if (!resource.TryGetProperty("supplementary_data", out var data) || data.ValueKind != JsonValueKind.Object ||
                    !data.TryGetProperty("related_ids", out var ids) || ids.ValueKind != JsonValueKind.Object)
                    return BadRequest();
                reference = Text(ids, "order_id");
                break;
            default:
                return NoContent();
        }

        if (string.IsNullOrWhiteSpace(reference)) return BadRequest();
        try
        {
            if (!paypal.Enabled || !await paypal.VerifyWebhook(Request.Headers, payload, cancellation))
                return Unauthorized();
            var payment = await db.Payments.AsNoTracking().Include(p => p.Order)
                .SingleOrDefaultAsync(p => p.PaymentMethod == Method && p.TransactionReference == reference, cancellation);
            if (payment == null || payment.Status != Pending) return NoContent();
            // Never grant access from the event body. Fetch and validate the order directly from PayPal.
            if (!await confirmation.Complete(payment, cancellation)) return StatusCode(503);
            return NoContent();
        }
        catch (Exception error) when (GatewayFailure(error, cancellation)) { return InvalidGatewayResponse(); }
    }

    private IActionResult Session(Payment payment, JsonElement order) => Json(new
    {
        orderId = payment.OrderId,
        checkoutUrl = Text(order, "status") is "APPROVED" or "COMPLETED" ? null : CheckoutUrl(order)
    });

    private static (int?, int?, int?) Key(OrderItem row) => (row.CourseId, row.EventId, row.InternshipId);
    private static bool IsValid(Order? order) => order?.TotalAmount is >= 0.01m and <= 999_999.99m;
    private static bool GatewayFailure(Exception error, CancellationToken cancellation) =>
        !cancellation.IsCancellationRequested && error is (HttpRequestException or JsonException or OperationCanceledException
            or InvalidOperationException or UriFormatException);
    private IActionResult ExistingOrder() => Conflict(new { error = "في طلب دفع سابق لنفس العناصر. كمّله من بوابته أو انتظر انتهاءه." });
    private IActionResult Invalid() => BadRequest(new { error = "راجع العناصر والسعر ثم حاول من جديد." });
    private IActionResult Unavailable() => StatusCode(503, new { error = "خدمة PayPal غير متاحة حاليًا." });
    private IActionResult InvalidGatewayResponse() => StatusCode(502, new { error = "تعذّر التحقق من طلب PayPal." });
}
