using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class ProjectsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly Masterpice.PublishedCovers _covers;

    public ProjectsController(ApplicationDbContext context, Masterpice.PublishedCovers covers)
    {
        _context = context;
        _covers = covers;
    }

    // GET: Projects
    public async Task<IActionResult> Index()
    {
        return View(await _context.Projects.ToListAsync());
    }

    // GET: Projects/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var project = await _context.Projects
            .FirstOrDefaultAsync(m => m.Id == id);
        if (project == null)
        {
            return NotFound();
        }

        return View(project);
    }

    // GET: Projects/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Projects/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(Masterpice.PublishedCovers.RequestLimit)]
    public async Task<IActionResult> Create([Bind("OwnerUserId,Title,Description,Requirements,PublisherDetails,ImageUrl,DetailsPdfUrl,Category,ProjectType,Skills,Budget,DurationDays,Deadline,Status,CreatedAt")] Project project, IFormFile? coverImage)
    {
        ModelState.Remove(nameof(Project.OwnerUser));
        ModelState.Remove(nameof(Project.Applications));
        ModelState.Remove(nameof(Project.Favorites));
        ModelState.Remove(nameof(Project.Chats));
        ModelState.Remove(nameof(Project.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                using var uploaded = await _covers.Write(coverImage, Request.PathBase, HttpContext.RequestAborted);
                if (uploaded != null) project.ImageUrl = uploaded.Url;
                _context.Add(project);
                await _context.SaveChangesAsync();
                uploaded?.Commit();
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError("coverImage", error.Message);
                return View(project);
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(project);
    }

    // GET: Projects/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var project = await _context.Projects.FindAsync(id);
        if (project == null)
        {
            return NotFound();
        }
        return View(project);
    }

    // POST: Projects/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(Masterpice.PublishedCovers.RequestLimit)]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,OwnerUserId,Title,Description,Requirements,PublisherDetails,ImageUrl,DetailsPdfUrl,Category,ProjectType,Skills,Budget,DurationDays,Deadline,Status,CreatedAt")] Project project, IFormFile? coverImage)
    {
        if (id != project.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(Project.OwnerUser));
        ModelState.Remove(nameof(Project.Applications));
        ModelState.Remove(nameof(Project.Favorites));
        ModelState.Remove(nameof(Project.Chats));
        ModelState.Remove(nameof(Project.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                using var uploaded = await _covers.Write(coverImage, Request.PathBase, HttpContext.RequestAborted);
                if (uploaded != null) project.ImageUrl = uploaded.Url;
                _context.Update(project);
                await _context.SaveChangesAsync();
                uploaded?.Commit();
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError("coverImage", error.Message);
                return View(project);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProjectExists(project.Id))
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
                return View(project);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(project);
    }

    // GET: Projects/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var project = await _context.Projects
            .FirstOrDefaultAsync(m => m.Id == id);
        if (project == null)
        {
            return NotFound();
        }

        return View(project);
    }

    // POST: Projects/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var project = await _context.Projects.FindAsync(id);
        if (project != null)
        {
            _context.Projects.Remove(project);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (ProjectExists(project.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", project);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool ProjectExists(int? id)
    {
        return _context.Projects.Any(e => e.Id == id);
    }
}
