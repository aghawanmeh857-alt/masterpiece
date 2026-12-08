using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class UserFollowsController : Controller
{
    private readonly ApplicationDbContext _context;

    public UserFollowsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: UserFollows
    public async Task<IActionResult> Index()
    {
        return View(await _context.UserFollows.ToListAsync());
    }

    // GET: UserFollows/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userFollow = await _context.UserFollows
            .FirstOrDefaultAsync(m => m.Id == id);
        if (userFollow == null)
        {
            return NotFound();
        }

        return View(userFollow);
    }

    // GET: UserFollows/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: UserFollows/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("FollowerUserId,FollowedUserId,CreatedAt")] UserFollow userFollow)
    {
        ModelState.Remove(nameof(UserFollow.FollowerUser));
        ModelState.Remove(nameof(UserFollow.FollowedUser));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Add(userFollow);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(userFollow);
    }

    // GET: UserFollows/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userFollow = await _context.UserFollows.FindAsync(id);
        if (userFollow == null)
        {
            return NotFound();
        }
        return View(userFollow);
    }

    // POST: UserFollows/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,FollowerUserId,FollowedUserId,CreatedAt")] UserFollow userFollow)
    {
        if (id != userFollow.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(UserFollow.FollowerUser));
        ModelState.Remove(nameof(UserFollow.FollowedUser));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(userFollow);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!UserFollowExists(userFollow.Id))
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
                return View(userFollow);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(userFollow);
    }

    // GET: UserFollows/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userFollow = await _context.UserFollows
            .FirstOrDefaultAsync(m => m.Id == id);
        if (userFollow == null)
        {
            return NotFound();
        }

        return View(userFollow);
    }

    // POST: UserFollows/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userFollow = await _context.UserFollows.FindAsync(id);
        if (userFollow != null)
        {
            _context.UserFollows.Remove(userFollow);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (UserFollowExists(userFollow.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", userFollow);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool UserFollowExists(int? id)
    {
        return _context.UserFollows.Any(e => e.Id == id);
    }
}
