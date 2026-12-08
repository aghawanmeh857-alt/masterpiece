using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class UserActivitiesController : Controller
{
    private readonly ApplicationDbContext _context;

    public UserActivitiesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: UserActivities
    public async Task<IActionResult> Index()
    {
        return View(await _context.UserActivities.ToListAsync());
    }

    // GET: UserActivities/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userActivity = await _context.UserActivities
            .FirstOrDefaultAsync(m => m.Id == id);
        if (userActivity == null)
        {
            return NotFound();
        }

        return View(userActivity);
    }

    // GET: UserActivities/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: UserActivities/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("UserId,ActorUserId,ActivityType,Title,Description,PreviousStatus,NewStatus,ProjectId,JobId,InternshipId,CourseId,EventId,LessonId,ProjectApplicationId,JobApplicationId,InternshipApplicationId,EnrollmentId,EventRegistrationId,OrderId,ChatId,CreatedAt")] UserActivity userActivity)
    {
        ModelState.Remove(nameof(UserActivity.User));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Add(userActivity);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(userActivity);
    }

    // GET: UserActivities/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userActivity = await _context.UserActivities.FindAsync(id);
        if (userActivity == null)
        {
            return NotFound();
        }
        return View(userActivity);
    }

    // POST: UserActivities/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,UserId,ActorUserId,ActivityType,Title,Description,PreviousStatus,NewStatus,ProjectId,JobId,InternshipId,CourseId,EventId,LessonId,ProjectApplicationId,JobApplicationId,InternshipApplicationId,EnrollmentId,EventRegistrationId,OrderId,ChatId,CreatedAt")] UserActivity userActivity)
    {
        if (id != userActivity.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(UserActivity.User));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(userActivity);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!UserActivityExists(userActivity.Id))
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
                return View(userActivity);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(userActivity);
    }

    // GET: UserActivities/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userActivity = await _context.UserActivities
            .FirstOrDefaultAsync(m => m.Id == id);
        if (userActivity == null)
        {
            return NotFound();
        }

        return View(userActivity);
    }

    // POST: UserActivities/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userActivity = await _context.UserActivities.FindAsync(id);
        if (userActivity != null)
        {
            _context.UserActivities.Remove(userActivity);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (UserActivityExists(userActivity.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", userActivity);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool UserActivityExists(int? id)
    {
        return _context.UserActivities.Any(e => e.Id == id);
    }
}
