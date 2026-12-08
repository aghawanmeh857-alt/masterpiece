using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class CourseEnrollmentsController : Controller
{
    private readonly ApplicationDbContext _context;

    public CourseEnrollmentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: CourseEnrollments
    public async Task<IActionResult> Index()
    {
        return View(await _context.CourseEnrollments.ToListAsync());
    }

    // GET: CourseEnrollments/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var courseEnrollment = await _context.CourseEnrollments
            .FirstOrDefaultAsync(m => m.Id == id);
        if (courseEnrollment == null)
        {
            return NotFound();
        }

        return View(courseEnrollment);
    }

    // GET: CourseEnrollments/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: CourseEnrollments/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("UserId,CourseId,OrderItemId,Status,EnrolledAt,CompletedAt")] CourseEnrollment courseEnrollment)
    {
        ModelState.Remove(nameof(CourseEnrollment.User));
        ModelState.Remove(nameof(CourseEnrollment.Course));
        ModelState.Remove(nameof(CourseEnrollment.ProgressEntries));
        ModelState.Remove(nameof(CourseEnrollment.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Add(courseEnrollment);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(courseEnrollment);
    }

    // GET: CourseEnrollments/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var courseEnrollment = await _context.CourseEnrollments.FindAsync(id);
        if (courseEnrollment == null)
        {
            return NotFound();
        }
        return View(courseEnrollment);
    }

    // POST: CourseEnrollments/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,UserId,CourseId,OrderItemId,Status,EnrolledAt,CompletedAt")] CourseEnrollment courseEnrollment)
    {
        if (id != courseEnrollment.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(CourseEnrollment.User));
        ModelState.Remove(nameof(CourseEnrollment.Course));
        ModelState.Remove(nameof(CourseEnrollment.ProgressEntries));
        ModelState.Remove(nameof(CourseEnrollment.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(courseEnrollment);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CourseEnrollmentExists(courseEnrollment.Id))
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
                return View(courseEnrollment);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(courseEnrollment);
    }

    // GET: CourseEnrollments/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var courseEnrollment = await _context.CourseEnrollments
            .FirstOrDefaultAsync(m => m.Id == id);
        if (courseEnrollment == null)
        {
            return NotFound();
        }

        return View(courseEnrollment);
    }

    // POST: CourseEnrollments/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var courseEnrollment = await _context.CourseEnrollments.FindAsync(id);
        if (courseEnrollment != null)
        {
            _context.CourseEnrollments.Remove(courseEnrollment);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (CourseEnrollmentExists(courseEnrollment.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", courseEnrollment);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool CourseEnrollmentExists(int? id)
    {
        return _context.CourseEnrollments.Any(e => e.Id == id);
    }
}
