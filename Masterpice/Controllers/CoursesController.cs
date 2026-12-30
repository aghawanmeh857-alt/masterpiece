using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class CoursesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly Masterpice.PublishedCovers _covers;

    public CoursesController(ApplicationDbContext context, Masterpice.PublishedCovers covers)
    {
        _context = context;
        _covers = covers;
    }

    // GET: Courses
    public async Task<IActionResult> Index()
    {
        return View(await _context.Courses.ToListAsync());
    }

    // GET: Courses/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var course = await _context.Courses
            .FirstOrDefaultAsync(m => m.Id == id);
        if (course == null)
        {
            return NotFound();
        }

        ViewData["CourseLessons"] = await _context.CourseLessons.AsNoTracking()
            .Where(lesson => lesson.CourseId == course.Id)
            .OrderBy(lesson => lesson.SortOrder).ThenBy(lesson => lesson.Id)
            .ToListAsync();
        ViewData["SandboxPayments"] = await Masterpice.SandboxPaymentSummary.ReadAsync(_context.OrderItems.Where(item => item.CourseId == id), HttpContext.RequestAborted);
        return View("ScaffoldDetails", course);
    }

    // GET: Courses/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Courses/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(Masterpice.PublishedCovers.RequestLimit)]
    public async Task<IActionResult> Create([Bind("Title,Description,Price,Category,Skills,Capacity")] Course course, IFormFile? coverImage, IFormFile? publicationPdf)
    {
        course.Status = "Draft";
        ModelState.Remove(nameof(Course.Lessons));
        ModelState.Remove(nameof(Course.OrderItems));
        ModelState.Remove(nameof(Course.Enrollments));
        ModelState.Remove(nameof(Course.CartItems));
        ModelState.Remove(nameof(Course.Favorites));
        ModelState.Remove(nameof(Course.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                using var uploaded = await _covers.WritePublication(
                    new Masterpice.PublishedCovers.PublishInput<Course>(course, coverImage, false, publicationPdf, false),
                    Request.PathBase, HttpContext.RequestAborted);
                course.ImageUrl = uploaded.CoverUrl ?? course.ImageUrl;
                course.DetailsPdfUrl = uploaded.PdfUrl ?? course.DetailsPdfUrl;
                course.CreatedAt = DateTime.UtcNow;
                _context.Add(course);
                await _context.SaveChangesAsync();
                uploaded?.Commit();
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError(string.Empty, error.Message);
                return View(course);
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "تعذّر الحفظ. تحقق من أرقام السجلات المرتبطة وأن السجل غير موجود مسبقًا.");
            }
        }
        return View(course);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(int id, CancellationToken cancellation)
    {
        // Without a lesson nobody can learn from the course or finish it.
        if (!await _context.CourseLessons.AnyAsync(lesson => lesson.CourseId == id && lesson.Title != null, cancellation))
        {
            TempData["CoursePublishNotice"] = "أضف درسًا واحدًا على الأقل من «إدارة الدروس» قبل نشر الدورة.";
            return RedirectToAction(nameof(Index), new { theme = Request.Query["theme"].ToString() });
        }
        var published = await _context.Courses.Where(course => course.Id == id && course.Status == "Draft")
            .ExecuteUpdateAsync(setters => setters.SetProperty(course => course.Status, "Published"), cancellation);
        TempData["CoursePublishNotice"] = published == 1
            ? "تم نشر الدورة في الأكاديمية."
            : "يمكن نشر الدورات المحفوظة كمسودة فقط.";
        return RedirectToAction(nameof(Index), new { theme = Request.Query["theme"].ToString() });
    }

    // GET: Courses/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var course = await _context.Courses.FindAsync(id);
        if (course == null)
        {
            return NotFound();
        }
        return View(course);
    }

    // POST: Courses/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(Masterpice.PublishedCovers.RequestLimit)]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,Title,Description,Price,Category,Skills,Capacity")] Course course, IFormFile? coverImage, IFormFile? publicationPdf)
    {
        if (id != course.Id)
        {
            return NotFound();
        }

        var previous = await _context.Courses.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (previous == null) return NotFound();
        course.AdminUserId = previous.AdminUserId;
        course.CompanyId = previous.CompanyId;
        course.ImageUrl = previous.ImageUrl;
        course.DetailsPdfUrl = previous.DetailsPdfUrl;
        course.DurationMinutes = previous.DurationMinutes;
        course.Level = previous.Level;
        course.InstructorName = previous.InstructorName;
        course.CreatedAt = previous.CreatedAt;
        course.Status = previous.Status;

        ModelState.Remove(nameof(Course.Lessons));
        ModelState.Remove(nameof(Course.OrderItems));
        ModelState.Remove(nameof(Course.Enrollments));
        ModelState.Remove(nameof(Course.CartItems));
        ModelState.Remove(nameof(Course.Favorites));
        ModelState.Remove(nameof(Course.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                using var uploaded = await _covers.WritePublication(
                    new Masterpice.PublishedCovers.PublishInput<Course>(course, coverImage, false, publicationPdf, false),
                    Request.PathBase, HttpContext.RequestAborted);
                course.ImageUrl = uploaded.CoverUrl ?? course.ImageUrl;
                course.DetailsPdfUrl = uploaded.PdfUrl ?? course.DetailsPdfUrl;
                _context.Update(course);
                await _context.SaveChangesAsync();
                uploaded?.Commit();
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError(string.Empty, error.Message);
                return View(course);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CourseExists(course.Id))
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
                return View(course);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(course);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var model = await _context.Courses.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id);
        if (model == null) return NotFound();
        var preview = await HttpContext.RequestServices.GetRequiredService<Masterpice.ContentRemoval>()
            .Preview("courses", id.Value, null, HttpContext.RequestAborted);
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
                .Execute("courses", id.Value, null, stamp, HttpContext.RequestAborted))
            {
                TempData["RemovalNotice"] = "تم حذف المحتوى وتوابعه مع حفظ الحسابات والسجلات المالية.";
                return RedirectToAction(nameof(Index), new { theme = Request.Query["theme"].ToString() });
            }
            ModelState.AddModelError("", "تغيّرت البيانات. راجع الأعداد قبل التأكيد مجددًا.");
        }
        catch (Exception error) when (error is DbUpdateException or Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<CoursesController>>()
                .LogError(error, "Content deletion failed for courses {Id}", id);
            ModelState.AddModelError("", "تعذّر إتمام الحذف. لم يتم حفظ أي تغيير.");
        }
        return await Delete(id);
    }

    private bool CourseExists(int? id)
    {
        return _context.Courses.Any(e => e.Id == id);
    }
}
