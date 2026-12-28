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
    // Lessons are managed inside their course.
    public IActionResult Index() =>
        RedirectToAction("Index", "Courses", new { theme = Request.Query["theme"].ToString() });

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
    public async Task<IActionResult> Create(int? courseId, CancellationToken cancellation)
    {
        if (courseId.HasValue)
        {
            var course = await _context.Courses.AsNoTracking().SingleOrDefaultAsync(row => row.Id == courseId, cancellation);
            if (course == null) return NotFound();
            ViewData["LessonCourseTitle"] = course.Title ?? "الدورة";
            ViewData["FromCourse"] = course.Id;
            return View(new CourseLesson { CourseId = course.Id });
        }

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
    public async Task<IActionResult> Create([Bind("CourseId,Title,Content")] CourseLesson courseLesson, IFormFile? video, CancellationToken cancellation, int? fromCourse)
    {
        ModelState.Remove(nameof(CourseLesson.Course));
        ModelState.Remove(nameof(CourseLesson.ProgressEntries));
        ModelState.Remove(nameof(CourseLesson.Activities));

        if (fromCourse.HasValue && fromCourse != courseLesson.CourseId) return BadRequest();
        var course = await _context.Courses.AsNoTracking().SingleOrDefaultAsync(row => row.Id == courseLesson.CourseId, cancellation);
        if (course == null) ModelState.AddModelError(nameof(CourseLesson.CourseId), "اختر دورة موجودة من القائمة.");
        ViewData["FromCourse"] = fromCourse;
        if (fromCourse.HasValue) ViewData["LessonCourseTitle"] = course?.Title ?? "الدورة";
        else await LoadCourseOptions(cancellation);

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
                return fromCourse.HasValue
                    ? RedirectToAction("Details", "Courses", new { id = courseLesson.CourseId, theme = Request.Query["theme"].ToString() })
                    : RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "تعذّر الحفظ. تحقق من أرقام السجلات المرتبطة وأن السجل غير موجود مسبقًا.");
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
    public async Task<IActionResult> Edit(int? id, int? fromCourse)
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
        ViewData["FromCourse"] = fromCourse == courseLesson.CourseId ? fromCourse : null;
        return View(courseLesson);
    }

    // POST: CourseLessons/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(LessonVideos.MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = LessonVideos.MaxFileSize)]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,CourseId,Title,Content")] CourseLesson courseLesson, IFormFile? video, CancellationToken cancellation, int? fromCourse)
    {
        if (id != courseLesson.Id) return NotFound();
        if (fromCourse.HasValue && fromCourse != courseLesson.CourseId) return BadRequest();
        ViewData["FromCourse"] = fromCourse;
        var current = await _context.CourseLessons.FindAsync([courseLesson.Id], cancellation);
        if (current == null) return NotFound();
        if (fromCourse.HasValue && fromCourse != current.CourseId) return BadRequest();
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
                var sourceCourse = current.CourseId;
                var destinationCourse = courseLesson.CourseId;
                var firstCourse = Math.Min(sourceCourse, destinationCourse);
                var secondCourse = Math.Max(sourceCourse, destinationCourse);
                if (!await CourseSeats.Lock(_context, firstCourse, cancellation)) return StatusCode(503);
                if (secondCourse != firstCourse && !await CourseSeats.Lock(_context, secondCourse, cancellation))
                    return StatusCode(503);

                await _context.Entry(current).ReloadAsync(cancellation);
                if (_context.Entry(current).State == EntityState.Detached) return NotFound();
                if (current.CourseId != sourceCourse) return Conflict();
                courseLesson.SortOrder = sourceCourse != destinationCourse
                    ? await NextSortOrder(destinationCourse, cancellation)
                    : current.SortOrder;
                if (uploaded == null) courseLesson.VideoUrl = current.VideoUrl;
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
                ModelState.AddModelError(string.Empty, "تعذّر الحفظ. تحقق من أرقام السجلات المرتبطة وأن السجل غير موجود مسبقًا.");
                return View(courseLesson);
            }

            return fromCourse.HasValue
                    ? RedirectToAction("Details", "Courses", new { id = courseLesson.CourseId, theme = Request.Query["theme"].ToString() })
                    : RedirectToAction(nameof(Index));
        }
        return View(courseLesson);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var model = await _context.CourseLessons.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id);
        if (model == null) return NotFound();
        var preview = await HttpContext.RequestServices.GetRequiredService<Masterpice.ContentRemoval>()
            .Preview("lessons", id.Value, null, HttpContext.RequestAborted);
        if (preview == null) return NotFound();
        ViewData["Removal"] = preview;
        ViewData["FromCourse"] = Request.Query["fromCourse"] == model.CourseId.ToString() ? model.CourseId : null;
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
            var courseId = await _context.CourseLessons.Where(row => row.Id == id)
                .Select(row => (int?)row.CourseId).SingleOrDefaultAsync(HttpContext.RequestAborted);
            if (await HttpContext.RequestServices.GetRequiredService<Masterpice.ContentRemoval>()
                .Execute("lessons", id.Value, null, stamp, HttpContext.RequestAborted))
            {
                TempData["RemovalNotice"] = "تم حذف المحتوى وتوابعه مع حفظ الحسابات والسجلات المالية.";
                if (courseId.HasValue && Request.Query["fromCourse"] == courseId.Value.ToString())
                    return RedirectToAction("Details", "Courses", new { id = courseId, theme = Request.Query["theme"].ToString() });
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Move(int id, int courseId, int direction, CancellationToken cancellation)
    {
        if (direction is not (-1 or 1)) return BadRequest();

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellation);
        if (!await CourseSeats.Lock(_context, courseId, cancellation)) return StatusCode(503);
        var lessons = await _context.CourseLessons.Where(row => row.CourseId == courseId)
            .OrderBy(row => row.SortOrder).ThenBy(row => row.Id).ToListAsync(cancellation);
        var index = lessons.FindIndex(row => row.Id == id);
        if (index < 0) return NotFound();

        var destination = index + direction;
        if (destination >= 0 && destination < lessons.Count)
        {
            (lessons[index], lessons[destination]) = (lessons[destination], lessons[index]);
            for (var order = 0; order < lessons.Count; order++)
                lessons[order].SortOrder = order + 1;
            await _context.SaveChangesAsync(cancellation);
        }
        await transaction.CommitAsync(cancellation);
        return RedirectToAction("Details", "Courses", new { id = courseId, theme = Request.Query["theme"].ToString() });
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
