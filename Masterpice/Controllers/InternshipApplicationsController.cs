using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class InternshipApplicationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public InternshipApplicationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: InternshipApplications
    public async Task<IActionResult> Index()
    {
        return View(await _context.InternshipApplications.ToListAsync());
    }

    // GET: InternshipApplications/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var internshipApplication = await _context.InternshipApplications
            .FirstOrDefaultAsync(m => m.Id == id);
        if (internshipApplication == null)
        {
            return NotFound();
        }

        return View(internshipApplication);
    }

    // GET: InternshipApplications/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: InternshipApplications/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("InternshipId,UserId,OrderItemId,FullName,Email,Phone,CoverLetter,Experience,PortfolioUrl,ResumeUrl,Status,ReviewedByUserId,ReviewedAt,AppliedAt")] InternshipApplication internshipApplication)
    {
        ModelState.Remove(nameof(InternshipApplication.Internship));
        ModelState.Remove(nameof(InternshipApplication.User));
        ModelState.Remove(nameof(InternshipApplication.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Add(internshipApplication);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(internshipApplication);
    }

    // GET: InternshipApplications/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var internshipApplication = await _context.InternshipApplications.FindAsync(id);
        if (internshipApplication == null)
        {
            return NotFound();
        }
        return View(internshipApplication);
    }

    // POST: InternshipApplications/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,InternshipId,UserId,OrderItemId,FullName,Email,Phone,CoverLetter,Experience,PortfolioUrl,ResumeUrl,Status,ReviewedByUserId,ReviewedAt,AppliedAt")] InternshipApplication internshipApplication)
    {
        if (id != internshipApplication.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(InternshipApplication.Internship));
        ModelState.Remove(nameof(InternshipApplication.User));
        ModelState.Remove(nameof(InternshipApplication.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(internshipApplication);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!InternshipApplicationExists(internshipApplication.Id))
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
                return View(internshipApplication);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(internshipApplication);
    }

    // GET: InternshipApplications/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var internshipApplication = await _context.InternshipApplications
            .FirstOrDefaultAsync(m => m.Id == id);
        if (internshipApplication == null)
        {
            return NotFound();
        }

        return View(internshipApplication);
    }

    // POST: InternshipApplications/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var internshipApplication = await _context.InternshipApplications.FindAsync(id);
        if (internshipApplication != null)
        {
            _context.InternshipApplications.Remove(internshipApplication);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (InternshipApplicationExists(internshipApplication.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", internshipApplication);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool InternshipApplicationExists(int? id)
    {
        return _context.InternshipApplications.Any(e => e.Id == id);
    }
}
