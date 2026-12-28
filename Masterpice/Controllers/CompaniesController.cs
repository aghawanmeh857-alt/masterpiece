using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class CompaniesController : Controller
{
    private readonly ApplicationDbContext _context;

    public CompaniesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Companies
    public async Task<IActionResult> Index()
    {
        return View(await _context.Companies.ToListAsync());
    }

    // GET: Companies/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var company = await _context.Companies
            .FirstOrDefaultAsync(m => m.Id == id);
        if (company == null)
        {
            return NotFound();
        }

        return View(company);
    }

    // GET: Companies/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Companies/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("OwnerUserId,Name,Description,LogoUrl,Email,Phone,WebsiteUrl,Address")] Company company)
    {
        ModelState.Remove(nameof(Company.OwnerUser));
        ModelState.Remove(nameof(Company.Courses));
        ModelState.Remove(nameof(Company.Jobs));
        ModelState.Remove(nameof(Company.Internships));
        ModelState.Remove(nameof(Company.Events));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Add(company);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "تعذّر الحفظ. تحقق من أرقام السجلات المرتبطة وأن السجل غير موجود مسبقًا.");
            }
        }
        return View(company);
    }

    // GET: Companies/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var company = await _context.Companies.FindAsync(id);
        if (company == null)
        {
            return NotFound();
        }
        return View(company);
    }

    // POST: Companies/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,OwnerUserId,Name,Description,LogoUrl,Email,Phone,WebsiteUrl,Address")] Company company)
    {
        if (id != company.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(Company.OwnerUser));
        ModelState.Remove(nameof(Company.Courses));
        ModelState.Remove(nameof(Company.Jobs));
        ModelState.Remove(nameof(Company.Internships));
        ModelState.Remove(nameof(Company.Events));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(company);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CompanyExists(company.Id))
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
                return View(company);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(company);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var model = await _context.Companies.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id);
        if (model == null) return NotFound();
        var preview = await HttpContext.RequestServices.GetRequiredService<Masterpice.ContentRemoval>()
            .Preview("companies", id.Value, null, HttpContext.RequestAborted);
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
                .Execute("companies", id.Value, null, stamp, HttpContext.RequestAborted))
            {
                TempData["RemovalNotice"] = "تم حذف المحتوى وتوابعه مع حفظ الحسابات والسجلات المالية.";
                return RedirectToAction(nameof(Index), new { theme = Request.Query["theme"].ToString() });
            }
            ModelState.AddModelError("", "تغيّرت البيانات. راجع الأعداد قبل التأكيد مجددًا.");
        }
        catch (Exception error) when (error is DbUpdateException or Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<CompaniesController>>()
                .LogError(error, "Content deletion failed for companies {Id}", id);
            ModelState.AddModelError("", "تعذّر إتمام الحذف. لم يتم حفظ أي تغيير.");
        }
        return await Delete(id);
    }

    private bool CompanyExists(int? id)
    {
        return _context.Companies.Any(e => e.Id == id);
    }
}
