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
    public async Task<IActionResult> Create([Bind("AdminUserId,CompanyId,Title,Description,ImageUrl,DetailsPdfUrl,Price,Category,Skills,InstructorName,Level,DurationMinutes,Capacity,Status,CreatedAt")] Course course, IFormFile? coverImage)
    {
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
                using var uploaded = await _covers.Write(coverImage, Request.PathBase, HttpContext.RequestAborted);
                if (uploaded != null) course.ImageUrl = uploaded.Url;
                _context.Add(course);
                await _context.SaveChangesAsync();
                uploaded?.Commit();
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError("coverImage", error.Message);
                return View(course);
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(course);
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
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,AdminUserId,CompanyId,Title,Description,ImageUrl,DetailsPdfUrl,Price,Category,Skills,InstructorName,Level,DurationMinutes,Capacity,Status,CreatedAt")] Course course, IFormFile? coverImage)
    {
        if (id != course.Id)
        {
            return NotFound();
        }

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
                using var uploaded = await _covers.Write(coverImage, Request.PathBase, HttpContext.RequestAborted);
                if (uploaded != null) course.ImageUrl = uploaded.Url;
                _context.Update(course);
                await _context.SaveChangesAsync();
                uploaded?.Commit();
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError("coverImage", error.Message);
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
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
                return View(course);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(course);
    }

    // GET: Courses/Delete/5
    public async Task<IActionResult> Delete(int? id)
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

        return View(course);
    }

    // POST: Courses/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var course = await _context.Courses.FindAsync(id);
        if (course != null)
        {
            _context.Courses.Remove(course);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (CourseExists(course.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", course);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool CourseExists(int? id)
    {
        return _context.Courses.Any(e => e.Id == id);
    }
}
