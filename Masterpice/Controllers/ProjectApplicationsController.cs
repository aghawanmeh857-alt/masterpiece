using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class ProjectApplicationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ProjectApplicationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: ProjectApplications
    public async Task<IActionResult> Index()
    {
        return View(await _context.ProjectApplications.ToListAsync());
    }

    // GET: ProjectApplications/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var projectApplication = await _context.ProjectApplications
            .FirstOrDefaultAsync(m => m.Id == id);
        if (projectApplication == null)
        {
            return NotFound();
        }

        return View(projectApplication);
    }

    // GET: ProjectApplications/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: ProjectApplications/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ProjectId,UserId,FullName,Email,Phone,CoverLetter,Experience,PortfolioUrl,ResumeUrl,ProposedAmount,Status,ReviewedByUserId,ReviewedAt,AppliedAt")] ProjectApplication projectApplication)
    {
        ModelState.Remove(nameof(ProjectApplication.Project));
        ModelState.Remove(nameof(ProjectApplication.User));
        ModelState.Remove(nameof(ProjectApplication.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Add(projectApplication);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(projectApplication);
    }

    // GET: ProjectApplications/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var projectApplication = await _context.ProjectApplications.FindAsync(id);
        if (projectApplication == null)
        {
            return NotFound();
        }
        return View(projectApplication);
    }

    // POST: ProjectApplications/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,ProjectId,UserId,FullName,Email,Phone,CoverLetter,Experience,PortfolioUrl,ResumeUrl,ProposedAmount,Status,ReviewedByUserId,ReviewedAt,AppliedAt")] ProjectApplication projectApplication)
    {
        if (id != projectApplication.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(ProjectApplication.Project));
        ModelState.Remove(nameof(ProjectApplication.User));
        ModelState.Remove(nameof(ProjectApplication.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(projectApplication);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProjectApplicationExists(projectApplication.Id))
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
                return View(projectApplication);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(projectApplication);
    }

    // GET: ProjectApplications/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var projectApplication = await _context.ProjectApplications
            .FirstOrDefaultAsync(m => m.Id == id);
        if (projectApplication == null)
        {
            return NotFound();
        }

        return View(projectApplication);
    }

    // POST: ProjectApplications/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var projectApplication = await _context.ProjectApplications.FindAsync(id);
        if (projectApplication != null)
        {
            _context.ProjectApplications.Remove(projectApplication);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (ProjectApplicationExists(projectApplication.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", projectApplication);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool ProjectApplicationExists(int? id)
    {
        return _context.ProjectApplications.Any(e => e.Id == id);
    }
}
