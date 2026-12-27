using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class CourseLessonsController : Controller
{
    private readonly ApplicationDbContext _context;

    private readonly LessonVideos _videos;

    public CourseLessonsController(ApplicationDbContext context, LessonVideos videos)
    {
        _context = context;
        _videos = videos;
    }

    // GET: CourseLessons
    public async Task<IActionResult> Index()
    {
        return View(await _context.CourseLessons.ToListAsync());
    }

    // GET: CourseLessons/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var courseLesson = await _context.CourseLessons
            .FirstOrDefaultAsync(m => m.Id == id);
        if (courseLesson == null)
        {
            return NotFound();
        }

        return View(courseLesson);
    }

    // GET: CourseLessons/Create
    public async Task<IActionResult> Create(CancellationToken cancellation)
    {
        await LoadCourseOptions(cancellation);
        return View();
    }

    private async Task LoadCourseOptions(CancellationToken cancellation)
    {
        var courses = await _context.Courses.AsNoTracking().OrderBy(c => c.Title).ThenBy(c => c.Id)
            .Select(c => new { c.Id, Title = c.Title ?? "دورة #" + c.Id }).ToListAsync(cancellation);
        ViewBag.CourseOptions = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(courses, "Id", "Title");
    }

    // POST: CourseLessons/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(LessonVideos.MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = LessonVideos.MaxFileSize)]
    public async Task<IActionResult> Create([Bind("CourseId,Title,Content")] CourseLesson courseLesson, IFormFile? video, CancellationToken cancellation)
    {
        ModelState.Remove(nameof(CourseLesson.Course));
        ModelState.Remove(nameof(CourseLesson.ProgressEntries));
        ModelState.Remove(nameof(CourseLesson.Activities));

        await LoadCourseOptions(cancellation);
        if (!await _context.Courses.AnyAsync(c => c.Id == courseLesson.CourseId, cancellation))
            ModelState.AddModelError(nameof(CourseLesson.CourseId), "اختر دورة موجودة من القائمة.");

        if (ModelState.IsValid)
        {
            using var uploaded = await SaveVideo(video, cancellation);
            if (!ModelState.IsValid) return View(courseLesson);
            courseLesson.VideoUrl = uploaded?.Url;
            try
            {
                await using var transaction = await _context.Database.BeginTransactionAsync(cancellation);
                if (!await CourseSeats.Lock(_context, courseLesson.CourseId, cancellation)) return StatusCode(503);
                courseLesson.SortOrder = await NextSortOrder(courseLesson.CourseId, cancellation);
                _context.Add(courseLesson);
                await _context.SaveChangesAsync(cancellation);
                await transaction.CommitAsync(cancellation);
                uploaded?.Commit();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(courseLesson);
    }

    private async Task<int> NextSortOrder(int courseId, CancellationToken cancellation)
    {
        var last = await _context.CourseLessons.Where(l => l.CourseId == courseId)
            .MaxAsync(l => l.SortOrder, cancellation);
        return Math.Max(0, last ?? 0) + 1;
    }

    // GET: CourseLessons/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var courseLesson = await _context.CourseLessons.FindAsync(id);
        if (courseLesson == null)
        {
            return NotFound();
        }
        return View(courseLesson);
    }

    // POST: CourseLessons/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(LessonVideos.MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = LessonVideos.MaxFileSize)]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,CourseId,Title,Content")] CourseLesson courseLesson, IFormFile? video, CancellationToken cancellation)
    {
        if (id != courseLesson.Id) return NotFound();
        var current = await _context.CourseLessons.FindAsync([courseLesson.Id], cancellation);
        if (current == null) return NotFound();
        courseLesson.VideoUrl = current.VideoUrl;
        courseLesson.AttachmentUrl = current.AttachmentUrl;
        courseLesson.DurationMinutes = current.DurationMinutes;
        courseLesson.SortOrder = current.SortOrder;

        ModelState.Remove(nameof(CourseLesson.Course));
        ModelState.Remove(nameof(CourseLesson.ProgressEntries));
        ModelState.Remove(nameof(CourseLesson.Activities));

        if (ModelState.IsValid)
        {
            using var uploaded = await SaveVideo(video, cancellation);
            if (!ModelState.IsValid) return View(courseLesson);
            if (uploaded != null) courseLesson.VideoUrl = uploaded.Url;
            try
            {
                await using var transaction = await _context.Database.BeginTransactionAsync(cancellation);
                if (current.CourseId != courseLesson.CourseId)
                {
                    if (!await CourseSeats.Lock(_context, courseLesson.CourseId, cancellation)) return StatusCode(503);
                    courseLesson.SortOrder = await NextSortOrder(courseLesson.CourseId, cancellation);
                }
                _context.Entry(current).CurrentValues.SetValues(courseLesson);
                await _context.SaveChangesAsync(cancellation);
                await transaction.CommitAsync(cancellation);
                uploaded?.Commit();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CourseLessonExists(courseLesson.Id))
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
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
                return View(courseLesson);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(courseLesson);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var model = await _context.CourseLessons.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id);
        if (model == null) return NotFound();
        var preview = await new Masterpice.ContentRemoval(_context)
            .Preview("lessons", id.Value, null, HttpContext.RequestAborted);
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
            if (await new Masterpice.ContentRemoval(_context)
                .Execute("lessons", id.Value, null, stamp, HttpContext.RequestAborted))
            {
                TempData["RemovalNotice"] = "تم حذف المحتوى وتوابعه مع حفظ الحسابات والسجلات المالية.";
                return RedirectToAction(nameof(Index), new { theme = Request.Query["theme"].ToString() });
            }
            ModelState.AddModelError("", "تغيّرت البيانات. راجع الأعداد قبل التأكيد مجددًا.");
        }
        catch (Exception error) when (error is DbUpdateException or Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<CourseLessonsController>>()
                .LogError(error, "Content deletion failed for courses {Id}", id);
            ModelState.AddModelError("", "تعذّر إتمام الحذف. لم يتم حفظ أي تغيير.");
        }
        return await Delete(id);
    }

    private async Task<LessonVideos.PendingVideo?> SaveVideo(IFormFile? video, CancellationToken cancellation)
    {
        try { return await _videos.Save(video, Request.PathBase, cancellation); }
        catch (InvalidDataException error)
        {
            ModelState.AddModelError("video", error.Message);
            return null;
        }
    }

    private bool CourseLessonExists(int? id)
    {
        return _context.CourseLessons.Any(e => e.Id == id);
    }
}
