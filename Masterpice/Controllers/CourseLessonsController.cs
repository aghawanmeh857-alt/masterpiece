using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class CourseLessonsController : Controller
{
    private readonly ApplicationDbContext _context;

    public CourseLessonsController(ApplicationDbContext context)
    {
        _context = context;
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
    public IActionResult Create()
    {
        return View();
    }

    // POST: CourseLessons/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("CourseId,Title,Content,VideoUrl,AttachmentUrl,SortOrder,DurationMinutes")] CourseLesson courseLesson)
    {
        ModelState.Remove(nameof(CourseLesson.Course));
        ModelState.Remove(nameof(CourseLesson.ProgressEntries));
        ModelState.Remove(nameof(CourseLesson.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Add(courseLesson);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(courseLesson);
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
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,CourseId,Title,Content,VideoUrl,AttachmentUrl,SortOrder,DurationMinutes")] CourseLesson courseLesson)
    {
        if (id != courseLesson.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(CourseLesson.Course));
        ModelState.Remove(nameof(CourseLesson.ProgressEntries));
        ModelState.Remove(nameof(CourseLesson.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(courseLesson);
                await _context.SaveChangesAsync();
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

    // GET: CourseLessons/Delete/5
    public async Task<IActionResult> Delete(int? id)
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

    // POST: CourseLessons/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var courseLesson = await _context.CourseLessons.FindAsync(id);
        if (courseLesson != null)
        {
            _context.CourseLessons.Remove(courseLesson);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (CourseLessonExists(courseLesson.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", courseLesson);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool CourseLessonExists(int? id)
    {
        return _context.CourseLessons.Any(e => e.Id == id);
    }
}
