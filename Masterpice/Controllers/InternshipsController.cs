using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class InternshipsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly Masterpice.PublishedCovers _covers;

    public InternshipsController(ApplicationDbContext context, Masterpice.PublishedCovers covers)
    {
        _context = context;
        _covers = covers;
    }

    // GET: Internships
    public async Task<IActionResult> Index()
    {
        return View(await _context.Internships.ToListAsync());
    }

    // GET: Internships/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var internship = await _context.Internships
            .FirstOrDefaultAsync(m => m.Id == id);
        if (internship == null)
        {
            return NotFound();
        }

        return View(internship);
    }

    // GET: Internships/Create
    [NonAction]
    public IActionResult Create()
    {
        return View();
    }

    // POST: Internships/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(Masterpice.PublishedCovers.RequestLimit)]
    [NonAction]
    public async Task<IActionResult> Create([Bind("CompanyId,Title,Description,Requirements,PublisherDetails,ImageUrl,DetailsPdfUrl,Category,Skills,WorkMode,Location,DurationMonths,Price,MonthlyStipend,Deadline,Status,CreatedAt")] Internship internship, IFormFile? coverImage)
    {
        ModelState.Remove(nameof(Internship.Company));
        ModelState.Remove(nameof(Internship.OrderItems));
        ModelState.Remove(nameof(Internship.Applications));
        ModelState.Remove(nameof(Internship.CartItems));
        ModelState.Remove(nameof(Internship.Favorites));
        ModelState.Remove(nameof(Internship.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                using var uploaded = await _covers.Write(coverImage, Request.PathBase, HttpContext.RequestAborted);
                if (uploaded != null) internship.ImageUrl = uploaded.Url;
                _context.Add(internship);
                await _context.SaveChangesAsync();
                uploaded?.Commit();
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError("coverImage", error.Message);
                return View(internship);
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "تعذّر الحفظ. تحقق من أرقام السجلات المرتبطة وأن السجل غير موجود مسبقًا.");
            }
        }
        return View(internship);
    }

    // GET: Internships/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var internship = await _context.Internships.FindAsync(id);
        if (internship == null)
        {
            return NotFound();
        }
        return View(internship);
    }

    // POST: Internships/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(Masterpice.PublishedCovers.RequestLimit)]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,CompanyId,Title,Description,Requirements,PublisherDetails,ImageUrl,DetailsPdfUrl,Category,Skills,WorkMode,Location,DurationMonths,Price,MonthlyStipend,Deadline,Status,CreatedAt")] Internship internship, IFormFile? coverImage)
    {
        if (id != internship.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(Internship.Company));
        ModelState.Remove(nameof(Internship.OrderItems));
        ModelState.Remove(nameof(Internship.Applications));
        ModelState.Remove(nameof(Internship.CartItems));
        ModelState.Remove(nameof(Internship.Favorites));
        ModelState.Remove(nameof(Internship.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                using var uploaded = await _covers.Write(coverImage, Request.PathBase, HttpContext.RequestAborted);
                if (uploaded != null) internship.ImageUrl = uploaded.Url;
                _context.Update(internship);
                await _context.SaveChangesAsync();
                uploaded?.Commit();
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError("coverImage", error.Message);
                return View(internship);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!InternshipExists(internship.Id))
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
                return View(internship);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(internship);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var model = await _context.Internships.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id);
        if (model == null) return NotFound();
        var preview = await HttpContext.RequestServices.GetRequiredService<Masterpice.ContentRemoval>()
            .Preview("internships", id.Value, null, HttpContext.RequestAborted);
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
                .Execute("internships", id.Value, null, stamp, HttpContext.RequestAborted))
            {
                TempData["RemovalNotice"] = "تم حذف المحتوى وتوابعه مع حفظ الحسابات والسجلات المالية.";
                return RedirectToAction(nameof(Index), new { theme = Request.Query["theme"].ToString() });
            }
            ModelState.AddModelError("", "تغيّرت البيانات. راجع الأعداد قبل التأكيد مجددًا.");
        }
        catch (Exception error) when (error is DbUpdateException or Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<InternshipsController>>()
                .LogError(error, "Content deletion failed for internships {Id}", id);
            ModelState.AddModelError("", "تعذّر إتمام الحذف. لم يتم حفظ أي تغيير.");
        }
        return await Delete(id);
    }

    private bool InternshipExists(int? id)
    {
        return _context.Internships.Any(e => e.Id == id);
    }
}
