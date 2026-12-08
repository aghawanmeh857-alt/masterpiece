using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class JobApplicationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public JobApplicationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: JobApplications
    public async Task<IActionResult> Index()
    {
        return View(await _context.JobApplications.ToListAsync());
    }

    // GET: JobApplications/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var jobApplication = await _context.JobApplications
            .FirstOrDefaultAsync(m => m.Id == id);
        if (jobApplication == null)
        {
            return NotFound();
        }

        return View(jobApplication);
    }

    // GET: JobApplications/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: JobApplications/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("JobId,UserId,FullName,Email,Phone,Location,ExperienceYears,CoverLetter,PortfolioUrl,ResumeUrl,Status,ReviewedByUserId,ReviewedAt,AppliedAt")] JobApplication jobApplication)
    {
        ModelState.Remove(nameof(JobApplication.Job));
        ModelState.Remove(nameof(JobApplication.User));
        ModelState.Remove(nameof(JobApplication.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Add(jobApplication);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(jobApplication);
    }

    // GET: JobApplications/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var jobApplication = await _context.JobApplications.FindAsync(id);
        if (jobApplication == null)
        {
            return NotFound();
        }
        return View(jobApplication);
    }

    // POST: JobApplications/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,JobId,UserId,FullName,Email,Phone,Location,ExperienceYears,CoverLetter,PortfolioUrl,ResumeUrl,Status,ReviewedByUserId,ReviewedAt,AppliedAt")] JobApplication jobApplication)
    {
        if (id != jobApplication.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(JobApplication.Job));
        ModelState.Remove(nameof(JobApplication.User));
        ModelState.Remove(nameof(JobApplication.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(jobApplication);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!JobApplicationExists(jobApplication.Id))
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
                return View(jobApplication);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(jobApplication);
    }

    // GET: JobApplications/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var jobApplication = await _context.JobApplications
            .FirstOrDefaultAsync(m => m.Id == id);
        if (jobApplication == null)
        {
            return NotFound();
        }

        return View(jobApplication);
    }

    // POST: JobApplications/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var jobApplication = await _context.JobApplications.FindAsync(id);
        if (jobApplication != null)
        {
            _context.JobApplications.Remove(jobApplication);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (JobApplicationExists(jobApplication.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", jobApplication);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool JobApplicationExists(int? id)
    {
        return _context.JobApplications.Any(e => e.Id == id);
    }
}
