using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class JobsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly Masterpice.PublishedCovers _covers;

    public JobsController(ApplicationDbContext context, Masterpice.PublishedCovers covers)
    {
        _context = context;
        _covers = covers;
    }

    // GET: Jobs
    public async Task<IActionResult> Index()
    {
        return View(await _context.Jobs.ToListAsync());
    }

    // GET: Jobs/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var job = await _context.Jobs
            .FirstOrDefaultAsync(m => m.Id == id);
        if (job == null)
        {
            return NotFound();
        }

        return View(job);
    }

    // GET: Jobs/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Jobs/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(Masterpice.PublishedCovers.RequestLimit)]
    public async Task<IActionResult> Create([Bind("CompanyId,Title,Description,Requirements,PublisherDetails,ImageUrl,DetailsPdfUrl,Category,Skills,WorkMode,EmploymentType,ExperienceLevel,Location,Salary,Deadline,Status,CreatedAt")] Job job, IFormFile? coverImage)
    {
        ModelState.Remove(nameof(Job.Company));
        ModelState.Remove(nameof(Job.Applications));
        ModelState.Remove(nameof(Job.Favorites));
        ModelState.Remove(nameof(Job.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                using var uploaded = await _covers.Write(coverImage, Request.PathBase, HttpContext.RequestAborted);
                if (uploaded != null) job.ImageUrl = uploaded.Url;
                _context.Add(job);
                await _context.SaveChangesAsync();
                uploaded?.Commit();
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError("coverImage", error.Message);
                return View(job);
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(job);
    }

    // GET: Jobs/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var job = await _context.Jobs.FindAsync(id);
        if (job == null)
        {
            return NotFound();
        }
        return View(job);
    }

    // POST: Jobs/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(Masterpice.PublishedCovers.RequestLimit)]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,CompanyId,Title,Description,Requirements,PublisherDetails,ImageUrl,DetailsPdfUrl,Category,Skills,WorkMode,EmploymentType,ExperienceLevel,Location,Salary,Deadline,Status,CreatedAt")] Job job, IFormFile? coverImage)
    {
        if (id != job.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(Job.Company));
        ModelState.Remove(nameof(Job.Applications));
        ModelState.Remove(nameof(Job.Favorites));
        ModelState.Remove(nameof(Job.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                using var uploaded = await _covers.Write(coverImage, Request.PathBase, HttpContext.RequestAborted);
                if (uploaded != null) job.ImageUrl = uploaded.Url;
                _context.Update(job);
                await _context.SaveChangesAsync();
                uploaded?.Commit();
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError("coverImage", error.Message);
                return View(job);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!JobExists(job.Id))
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
                return View(job);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(job);
    }

    // GET: Jobs/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var job = await _context.Jobs
            .FirstOrDefaultAsync(m => m.Id == id);
        if (job == null)
        {
            return NotFound();
        }

        return View(job);
    }

    // POST: Jobs/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var job = await _context.Jobs.FindAsync(id);
        if (job != null)
        {
            _context.Jobs.Remove(job);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (JobExists(job.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", job);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool JobExists(int? id)
    {
        return _context.Jobs.Any(e => e.Id == id);
    }
}
