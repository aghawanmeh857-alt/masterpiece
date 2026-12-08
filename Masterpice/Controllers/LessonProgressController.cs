using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class LessonProgressController : Controller
{
    private readonly ApplicationDbContext _context;

    public LessonProgressController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: LessonProgress
    public async Task<IActionResult> Index()
    {
        return View(await _context.LessonProgress.ToListAsync());
    }

    // GET: LessonProgress/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var lessonProgress = await _context.LessonProgress
            .FirstOrDefaultAsync(m => m.Id == id);
        if (lessonProgress == null)
        {
            return NotFound();
        }

        return View(lessonProgress);
    }

    // GET: LessonProgress/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: LessonProgress/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("EnrollmentId,LessonId,IsCompleted,PlaybackSeconds,Notes,UpdatedAt")] LessonProgress lessonProgress)
    {
        ModelState.Remove(nameof(LessonProgress.Enrollment));
        ModelState.Remove(nameof(LessonProgress.Lesson));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Add(lessonProgress);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(lessonProgress);
    }

    // GET: LessonProgress/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var lessonProgress = await _context.LessonProgress.FindAsync(id);
        if (lessonProgress == null)
        {
            return NotFound();
        }
        return View(lessonProgress);
    }

    // POST: LessonProgress/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,EnrollmentId,LessonId,IsCompleted,PlaybackSeconds,Notes,UpdatedAt")] LessonProgress lessonProgress)
    {
        if (id != lessonProgress.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(LessonProgress.Enrollment));
        ModelState.Remove(nameof(LessonProgress.Lesson));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(lessonProgress);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!LessonProgressExists(lessonProgress.Id))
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
                return View(lessonProgress);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(lessonProgress);
    }

    // GET: LessonProgress/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var lessonProgress = await _context.LessonProgress
            .FirstOrDefaultAsync(m => m.Id == id);
        if (lessonProgress == null)
        {
            return NotFound();
        }

        return View(lessonProgress);
    }

    // POST: LessonProgress/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var lessonProgress = await _context.LessonProgress.FindAsync(id);
        if (lessonProgress != null)
        {
            _context.LessonProgress.Remove(lessonProgress);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (LessonProgressExists(lessonProgress.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", lessonProgress);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool LessonProgressExists(int? id)
    {
        return _context.LessonProgress.Any(e => e.Id == id);
    }
}
