using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class EventsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly Masterpice.PublishedCovers _covers;

    public EventsController(ApplicationDbContext context, Masterpice.PublishedCovers covers)
    {
        _context = context;
        _covers = covers;
    }

    // GET: Events
    public async Task<IActionResult> Index()
    {
        return View(await _context.Events.ToListAsync());
    }

    // GET: Events/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var eventRecord = await _context.Events
            .FirstOrDefaultAsync(m => m.Id == id);
        if (eventRecord == null)
        {
            return NotFound();
        }

        return View(eventRecord);
    }

    // GET: Events/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Events/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(Masterpice.PublishedCovers.RequestLimit)]
    public async Task<IActionResult> Create([Bind("AdminUserId,CompanyId,Title,Description,ImageUrl,DetailsPdfUrl,Category,Location,MeetingUrl,StartsAt,EndsAt,Price,Capacity,Status,CreatedAt")] Event eventRecord, IFormFile? coverImage)
    {
        ModelState.Remove(nameof(Event.OrderItems));
        ModelState.Remove(nameof(Event.Registrations));
        ModelState.Remove(nameof(Event.CartItems));
        ModelState.Remove(nameof(Event.Favorites));
        ModelState.Remove(nameof(Event.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                using var uploaded = await _covers.Write(coverImage, Request.PathBase, HttpContext.RequestAborted);
                if (uploaded != null) eventRecord.ImageUrl = uploaded.Url;
                _context.Add(eventRecord);
                await _context.SaveChangesAsync();
                uploaded?.Commit();
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError("coverImage", error.Message);
                return View(eventRecord);
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(eventRecord);
    }

    // GET: Events/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var eventRecord = await _context.Events.FindAsync(id);
        if (eventRecord == null)
        {
            return NotFound();
        }
        return View(eventRecord);
    }

    // POST: Events/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(Masterpice.PublishedCovers.RequestLimit)]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,AdminUserId,CompanyId,Title,Description,ImageUrl,DetailsPdfUrl,Category,Location,MeetingUrl,StartsAt,EndsAt,Price,Capacity,Status,CreatedAt")] Event eventRecord, IFormFile? coverImage)
    {
        if (id != eventRecord.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(Event.OrderItems));
        ModelState.Remove(nameof(Event.Registrations));
        ModelState.Remove(nameof(Event.CartItems));
        ModelState.Remove(nameof(Event.Favorites));
        ModelState.Remove(nameof(Event.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                using var uploaded = await _covers.Write(coverImage, Request.PathBase, HttpContext.RequestAborted);
                if (uploaded != null) eventRecord.ImageUrl = uploaded.Url;
                _context.Update(eventRecord);
                await _context.SaveChangesAsync();
                uploaded?.Commit();
            }
            catch (InvalidDataException error)
            {
                ModelState.AddModelError("coverImage", error.Message);
                return View(eventRecord);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!EventExists(eventRecord.Id))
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
                return View(eventRecord);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(eventRecord);
    }

    // GET: Events/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var eventRecord = await _context.Events
            .FirstOrDefaultAsync(m => m.Id == id);
        if (eventRecord == null)
        {
            return NotFound();
        }

        return View(eventRecord);
    }

    // POST: Events/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var eventRecord = await _context.Events.FindAsync(id);
        if (eventRecord != null)
        {
            _context.Events.Remove(eventRecord);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (EventExists(eventRecord.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", eventRecord);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool EventExists(int? id)
    {
        return _context.Events.Any(e => e.Id == id);
    }
}
