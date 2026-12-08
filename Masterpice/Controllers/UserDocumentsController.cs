using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class UserDocumentsController : Controller
{
    private readonly ApplicationDbContext _context;

    public UserDocumentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: UserDocuments
    public async Task<IActionResult> Index()
    {
        return View(await _context.UserDocuments.ToListAsync());
    }

    // GET: UserDocuments/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userDocument = await _context.UserDocuments
            .FirstOrDefaultAsync(m => m.Id == id);
        if (userDocument == null)
        {
            return NotFound();
        }

        return View(userDocument);
    }

    // GET: UserDocuments/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: UserDocuments/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("UserId,DocumentType,FileName,FileUrl,FileType,FileSizeBytes,UploadedAt")] UserDocument userDocument)
    {
        ModelState.Remove(nameof(UserDocument.User));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Add(userDocument);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(userDocument);
    }

    // GET: UserDocuments/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userDocument = await _context.UserDocuments.FindAsync(id);
        if (userDocument == null)
        {
            return NotFound();
        }
        return View(userDocument);
    }

    // POST: UserDocuments/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,UserId,DocumentType,FileName,FileUrl,FileType,FileSizeBytes,UploadedAt")] UserDocument userDocument)
    {
        if (id != userDocument.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(UserDocument.User));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(userDocument);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!UserDocumentExists(userDocument.Id))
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
                return View(userDocument);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(userDocument);
    }

    // GET: UserDocuments/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userDocument = await _context.UserDocuments
            .FirstOrDefaultAsync(m => m.Id == id);
        if (userDocument == null)
        {
            return NotFound();
        }

        return View(userDocument);
    }

    // POST: UserDocuments/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var userDocument = await _context.UserDocuments.FindAsync(id);
        if (userDocument != null)
        {
            _context.UserDocuments.Remove(userDocument);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (UserDocumentExists(userDocument.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", userDocument);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool UserDocumentExists(int? id)
    {
        return _context.UserDocuments.Any(e => e.Id == id);
    }
}
