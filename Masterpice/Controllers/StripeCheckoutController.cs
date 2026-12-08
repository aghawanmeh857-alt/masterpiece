using System.Security.Claims;
using System.Text.Json;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Masterpice.StripeSandbox;

namespace Masterpice.Controllers;

[Authorize(Policy = "SaeiMember")]
[Route("checkout/stripe")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StripeCheckoutController(
    ApplicationDbContext db, CheckoutPricing pricing, StripeSandbox stripe,
    ILogger<StripeCheckoutController> logger) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost("quote")]
    [RequestSizeLimit(16_384)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Quote([FromBody] CheckoutRequest? request, CancellationToken cancellation)
    {
        if (!stripe.Enabled) return Unavailable();
        var order = await pricing.Price(UserId, request?.Items, cancellation);
        if (!ValidTotal(order)) return InvalidAmount();
        return Json(new { amountUsd = order!.TotalAmount });
    }

    [HttpPost("start")]
    [RequestSizeLimit(16_384)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start([FromBody] CheckoutRequest? request, CancellationToken cancellation)
    {
        if (!stripe.Enabled) return Unavailable();
        var order = await pricing.Price(UserId, request?.Items, cancellation);
        if (!ValidTotal(order)) return InvalidAmount();
        if (order!.TotalAmount != request!.AmountUsd)
            return Conflict(new { error = "تغيّر سعر الطلب. أعد فتح نافذة الدفع لمراجعة السعر." });

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
            var lockKey = "SaeiStripe:" + UserId;
            var lockResult = await db.Database.SqlQuery<int>($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = {lockKey},
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 3000;
                SELECT @result AS Value;
                """).ToListAsync(cancellation);
            if (lockResult[0] < 0)
                return StatusCode(503, new { error = "الطلب قيد المعالجة. حاول بعد لحظات." });

            var wanted = order.Items.Select(ItemKey).ToHashSet();
            var previous = await Payments().Include(row => row.Order.Items)
                .Where(row => row.Order.UserId == UserId && (row.Status == Pending || row.Status == Paid))
                .OrderByDescending(row => row.Id).ToListAsync(cancellation);
            foreach (var prior in previous)
            {
                if (!prior.Order.Items.Where(row => row.Price > 0).Select(ItemKey).Any(wanted.Contains)) continue;
                if (prior.Status == Paid) return Conflict(new { error = "سبق دفع رسوم أحد العناصر المختارة." });
                var existing = await stripe.Read(prior.TransactionReference!, cancellation);
                if (existing.Id != prior.TransactionReference || !existing.Matches(prior.Order)) return InvalidSession();
                if (existing.Status == "expired")
                {
                    prior.Status = Expired;
                    prior.Order.Status = Expired;
                    continue;
                }
                if (!wanted.SetEquals(prior.Order.Items.Select(ItemKey)) || prior.Amount != order.TotalAmount)
                    return Conflict(new { error = "يوجد طلب جارٍ فيه أحد العناصر المختارة. أكمل الطلب السابق أو انتظر انتهاء جلسته." });
                await db.SaveChangesAsync(cancellation);
                await transaction.CommitAsync(cancellation);
                return SessionResult(prior, existing);
            }

            order.Status = Pending;
            var payment = new Payment { PaymentMethod = Method, Status = Pending, Amount = order.TotalAmount, Order = order };
            db.Payments.Add(payment);
            await db.SaveChangesAsync(cancellation);
            var session = await stripe.Create(order, Request.PathBase.Value ?? "", cancellation);
            if (!session.Matches(order) || !ValidCheckoutUrl(session.Url)) return InvalidSession();
            payment.TransactionReference = session.Id;
            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
            logger.LogInformation("Stripe sandbox checkout created for order {OrderId}.", order.Id);
            return SessionResult(payment, session);
        }
        catch (Exception error) when (GatewayFailure(error, cancellation))
        {
            return GatewayUnavailable(error);
        }
    }

    [HttpPost("verify/{orderId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(int orderId, CancellationToken cancellation)
    {
        if (!stripe.Enabled) return Unavailable();
        var payment = await OwnedPayment(orderId, cancellation);
        if (payment == null) return NotFound();
        try
        {
            var confirmed = await ConfirmOwned(payment, cancellation);
            return Json(new { orderId, confirmed });
        }
        catch (Exception error) when (GatewayFailure(error, cancellation))
        {
            return GatewayUnavailable(error);
        }
    }

    [HttpGet("receipt/{orderId:int}")]
    public async Task<IActionResult> Receipt(int orderId, bool cancelled, CancellationToken cancellation)
    {
        if (!stripe.Enabled) return Unavailable();
        var payment = await OwnedPayment(orderId, cancellation);
        if (payment == null) return NotFound();
        try
        {
            var confirmed = !cancelled && await ConfirmOwned(payment, cancellation);
            return View("StripeReceipt", new StripeReceiptViewModel(orderId, confirmed, cancelled));
        }
        catch (Exception error) when (GatewayFailure(error, cancellation))
        {
            logger.LogWarning("Stripe sandbox could not verify receipt for order {OrderId}.", orderId);
            return View("StripeReceipt", new StripeReceiptViewModel(orderId, false, cancelled));
        }
    }

    [AllowAnonymous]
    [HttpPost("webhook")]
    [RequestSizeLimit(262_144)]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Webhook(CancellationToken cancellation)
    {
        if (!stripe.Enabled) return StatusCode(503);
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(cancellation);
        if (!stripe.VerifySignature(body, Request.Headers["Stripe-Signature"].ToString())) return BadRequest();
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.GetProperty("type").GetString() is not ("checkout.session.completed" or "checkout.session.async_payment_succeeded") ||
                root.GetProperty("livemode").GetBoolean()) return Ok();
            var sessionId = root.GetProperty("data").GetProperty("object").GetProperty("id").GetString();
            if (sessionId?.StartsWith("cs_test_", StringComparison.Ordinal) != true) return BadRequest();
            var payment = await Payments().AsNoTracking()
                .SingleOrDefaultAsync(row => row.TransactionReference == sessionId, cancellation);
            if (payment != null) await ConfirmOwned(payment, cancellation);
            return Ok();
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return BadRequest();
        }
        catch (Exception error) when (GatewayFailure(error, cancellation))
        {
            return GatewayUnavailable(error);
        }
    }

    private IQueryable<Payment> Payments() => db.Payments.Include(row => row.Order)
        .Where(row => row.PaymentMethod == Method);

    private Task<Payment?> OwnedPayment(int orderId, CancellationToken cancellation) => Payments().AsNoTracking()
        .SingleOrDefaultAsync(row => row.OrderId == orderId && row.Order.UserId == UserId, cancellation);

    private async Task<bool> ConfirmOwned(Payment payment, CancellationToken cancellation)
    {
        if (payment.Status == Paid) return true;
        if (payment.Status != Pending || payment.TransactionReference == null) return false;
        var session = await stripe.Read(payment.TransactionReference, cancellation);
        if (session.Id != payment.TransactionReference || !session.Matches(payment.Order) ||
            session.Status != "complete" || session.PaymentStatus != "paid") return false;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var time = DateTime.UtcNow;
        var changed = await db.Payments.Where(row => row.Id == payment.Id && row.Status == Pending)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.Status, Paid)
                .SetProperty(row => row.PaidAt, time), cancellation);
        if (changed == 0)
            return await db.Payments.AnyAsync(row => row.Id == payment.Id && row.Status == Paid, cancellation);

        await db.Orders.Where(row => row.Id == payment.OrderId)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.Status, Paid), cancellation);
        var items = await db.OrderItems.AsNoTracking().Where(row => row.OrderId == payment.OrderId).ToListAsync(cancellation);
        var user = payment.Order.UserId;
        foreach (var item in items)
        {
            if (item.CourseId is int course && !await db.CourseEnrollments.AnyAsync(
                row => row.UserId == user && row.CourseId == course, cancellation))
                db.CourseEnrollments.Add(new CourseEnrollment
                    { UserId = user, CourseId = course, OrderItemId = item.Id, Status = "Enrolled", EnrolledAt = time });
            if (item.EventId is int eventId && !await db.EventRegistrations.AnyAsync(
                row => row.UserId == user && row.EventId == eventId, cancellation))
                db.EventRegistrations.Add(new EventRegistration
                    { UserId = user, EventId = eventId, OrderItemId = item.Id, Status = "Registered", RegisteredAt = time });
        }
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        logger.LogInformation("Stripe sandbox payment confirmed for order {OrderId}.", payment.OrderId);
        return true;
    }

    private IActionResult SessionResult(Payment payment, StripeSession session)
    {
        if (session.Status != "complete" && !ValidCheckoutUrl(session.Url)) return InvalidSession();
        return Json(new { orderId = payment.OrderId, checkoutUrl = session.Status == "complete" ? null : session.Url });
    }

    private static bool ValidCheckoutUrl(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        uri.Scheme == "https" && uri.Host == "checkout.stripe.com" && uri.IsDefaultPort && uri.UserInfo.Length == 0;

    private static bool ValidTotal(Order? order) => order?.TotalAmount is >= 0.50m and <= 999_999.99m;
    private static (int?, int?, int?) ItemKey(OrderItem row) => (row.CourseId, row.EventId, row.InternshipId);
    private static bool GatewayFailure(Exception error, CancellationToken cancellation) =>
        !cancellation.IsCancellationRequested && error is (HttpRequestException or JsonException or OperationCanceledException);

    private IActionResult InvalidAmount() => BadRequest(new { error = "تأكد من العناصر المختارة. أقل إجمالي لبوابة Stripe هو 0.50 دولار." });
    private IActionResult InvalidSession() => StatusCode(502, new { error = "تعذّر مطابقة جلسة Stripe بالطلب." });
    private IActionResult Unavailable() => StatusCode(503, new { error = "Stripe غير مفعّل على الخادم. يلزم إعداد مفتاح Stripe التجريبي." });
    private IActionResult GatewayUnavailable(Exception error)
    {
        logger.LogWarning("Stripe sandbox request failed ({ErrorType}).", error.GetType().Name);
        return StatusCode(502, new { error = "تعذّر الاتصال ببوابة Stripe التجريبية. حاول مجددًا." });
    }
}
