using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class EventsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly Masterpice.PublishedCovers _covers;

    public EventsController(ApplicationDbContext context, Masterpice.PublishedCovers covers)
    {
        _context = context;
        _covers = covers;
    }

    // GET: Events
    public async Task<IActionResult> Index()
    {
        return View(await _context.Events.ToListAsync());
    }

    // GET: Events/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var eventRecord = await _context.Events
            .FirstOrDefaultAsync(m => m.Id == id);
        if (eventRecord == null)
        {
            return NotFound();
        }

        ViewData["SandboxPayments"] = await Masterpice.SandboxPaymentSummary.ReadAsync(_context.OrderItems.Where(item => item.EventId == id), HttpContext.RequestAborted);
        return View(eventRecord);
    }

    // GET: Events/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Events/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(Masterpice.PublishedCovers.RequestLimit)]
    public async Task<IActionResult> Create([Bind("Title,Description,Category,Location,StartsAt,EndsAt,Price,Capacity")] Event eventRecord, IFormFile? coverImage, IFormFile? publicationPdf)
    {
        ModelState.Remove(nameof(Event.OrderItems));
        ModelState.Remove(nameof(Event.Registrations));
        ModelState.Remove(nameof(Event.CartItems));
        ModelState.Remove(nameof(Event.Favorites));
        ModelState.Remove(nameof(Event.Activities));
        if (eventRecord.Capacity is null or < 1)
            ModelState.AddModelError(nameof(Event.Capacity), "حدّد عدد المقاعد، مقعد واحد على الأقل.");
        CheckDates(eventRecord, isNew: true);

        if (ModelState.IsValid)
        {
            try
            {
                using var uploaded = await _covers.WritePublication(new Masterpice.PublishedCovers.PublishInput<Event>(eventRecord, coverImage, false, publicationPdf, false), Request.PathBase, HttpContext.RequestAborted);
                eventRecord.ImageUrl = uploaded.CoverUrl ?? eventRecord.ImageUrl;
                eventRecord.DetailsPdfUrl = uploaded.PdfUrl ?? eventRecord.DetailsPdfUrl;
                eventRecord.Status = "Published";
                eventRecord.CreatedAt = DateTime.UtcNow;
                _context.Add(eventRecord);
                await _context.SaveChangesAsync();
                uploaded?.Commit();
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError(string.Empty, error.Message);
                return View(eventRecord);
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "تعذّر الحفظ. تحقق من أرقام السجلات المرتبطة وأن السجل غير موجود مسبقًا.");
            }
        }
        return View(eventRecord);
    }

    // An event ends after it starts, and a new one is still ahead. Editing a past event stays possible.
    private void CheckDates(Event record, bool isNew)
    {
        if (record.StartsAt == null)
            ModelState.AddModelError(nameof(Event.StartsAt), "حدّد موعد بداية الفعالية.");
        else if (isNew && record.StartsAt < Masterpice.OpportunityClock.Now)
            ModelState.AddModelError(nameof(Event.StartsAt), "موعد البداية مضى. اختر موعدًا قادمًا.");
        if (record.EndsAt != null && record.EndsAt <= record.StartsAt)
            ModelState.AddModelError(nameof(Event.EndsAt), "موعد النهاية لازم يكون بعد موعد البداية.");
    }

    // GET: Events/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var eventRecord = await _context.Events.FindAsync(id);
        if (eventRecord == null)
        {
            return NotFound();
        }
        return View(eventRecord);
    }

    // POST: Events/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(Masterpice.PublishedCovers.RequestLimit)]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,Title,Description,Category,Location,StartsAt,EndsAt,Price,Capacity")] Event eventRecord, IFormFile? coverImage, IFormFile? publicationPdf)
    {
        if (id != eventRecord.Id)
        {
            return NotFound();
        }

        var previous = await _context.Events.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id);
        if (previous == null) return NotFound();
        eventRecord.ImageUrl = previous.ImageUrl;
        eventRecord.DetailsPdfUrl = previous.DetailsPdfUrl;
        eventRecord.MeetingUrl = previous.MeetingUrl;
        eventRecord.CreatedAt = previous.CreatedAt;
        eventRecord.Status = previous.Status;
        eventRecord.AdminUserId = previous.AdminUserId;
        eventRecord.CompanyId = previous.CompanyId;

        ModelState.Remove(nameof(Event.OrderItems));
        ModelState.Remove(nameof(Event.Registrations));
        ModelState.Remove(nameof(Event.CartItems));
        ModelState.Remove(nameof(Event.Favorites));
        ModelState.Remove(nameof(Event.Activities));
        if (eventRecord.Capacity is null or < 1)
            ModelState.AddModelError(nameof(Event.Capacity), "حدّد عدد المقاعد، مقعد واحد على الأقل.");
        CheckDates(eventRecord, isNew: false);

        if (ModelState.IsValid)
        {
            try
            {
                using var uploaded = await _covers.WritePublication(new Masterpice.PublishedCovers.PublishInput<Event>(eventRecord, coverImage, false, publicationPdf, false), Request.PathBase, HttpContext.RequestAborted);
                eventRecord.ImageUrl = uploaded.CoverUrl ?? eventRecord.ImageUrl;
                eventRecord.DetailsPdfUrl = uploaded.PdfUrl ?? eventRecord.DetailsPdfUrl;
                _context.Update(eventRecord);
                await _context.SaveChangesAsync();
                uploaded?.Commit();
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError(string.Empty, error.Message);
                return View(eventRecord);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!EventExists(eventRecord.Id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "تعذّر الحفظ. تحقق من أرقام السجلات المرتبطة وأن السجل غير موجود مسبقًا.");
                return View(eventRecord);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(eventRecord);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var model = await _context.Events.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id);
        if (model == null) return NotFound();
        var preview = await HttpContext.RequestServices.GetRequiredService<Masterpice.ContentRemoval>()
            .Preview("events", id.Value, null, HttpContext.RequestAborted);
        if (preview == null) return NotFound();
        ViewData["Removal"] = preview;
        return View("Delete", model);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id, [FromForm] string? stamp, [FromForm] bool confirmRemoval)
    {
        if (id == null) return NotFound();
        if (!confirmRemoval || string.IsNullOrWhiteSpace(stamp))
        {
            ModelState.AddModelError("", "يرجى تأكيد الحذف النهائي.");
            return await Delete(id);
        }
        try
        {
            if (await HttpContext.RequestServices.GetRequiredService<Masterpice.ContentRemoval>()
                .Execute("events", id.Value, null, stamp, HttpContext.RequestAborted))
            {
                TempData["RemovalNotice"] = "تم حذف المحتوى وتوابعه مع حفظ الحسابات والسجلات المالية.";
                return RedirectToAction(nameof(Index), new { theme = Request.Query["theme"].ToString() });
            }
            ModelState.AddModelError("", "تغيّرت البيانات. راجع الأعداد قبل التأكيد مجددًا.");
        }
        catch (Exception error) when (error is DbUpdateException or Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<EventsController>>()
                .LogError(error, "Content deletion failed for events {Id}", id);
            ModelState.AddModelError("", "تعذّر إتمام الحذف. لم يتم حفظ أي تغيير.");
        }
        return await Delete(id);
    }

    private bool EventExists(int? id)
    {
        return _context.Events.Any(e => e.Id == id);
    }
}
