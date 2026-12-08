using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class EventRegistrationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public EventRegistrationsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: EventRegistrations
    public async Task<IActionResult> Index()
    {
        return View(await _context.EventRegistrations.ToListAsync());
    }

    // GET: EventRegistrations/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var eventRegistration = await _context.EventRegistrations
            .FirstOrDefaultAsync(m => m.Id == id);
        if (eventRegistration == null)
        {
            return NotFound();
        }

        return View(eventRegistration);
    }

    // GET: EventRegistrations/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: EventRegistrations/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("UserId,EventId,OrderItemId,Status,RegisteredAt")] EventRegistration eventRegistration)
    {
        ModelState.Remove(nameof(EventRegistration.User));
        ModelState.Remove(nameof(EventRegistration.Event));
        ModelState.Remove(nameof(EventRegistration.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Add(eventRegistration);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(eventRegistration);
    }

    // GET: EventRegistrations/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var eventRegistration = await _context.EventRegistrations.FindAsync(id);
        if (eventRegistration == null)
        {
            return NotFound();
        }
        return View(eventRegistration);
    }

    // POST: EventRegistrations/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,UserId,EventId,OrderItemId,Status,RegisteredAt")] EventRegistration eventRegistration)
    {
        if (id != eventRegistration.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(EventRegistration.User));
        ModelState.Remove(nameof(EventRegistration.Event));
        ModelState.Remove(nameof(EventRegistration.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(eventRegistration);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!EventRegistrationExists(eventRegistration.Id))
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
                return View(eventRegistration);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(eventRegistration);
    }

    // GET: EventRegistrations/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var eventRegistration = await _context.EventRegistrations
            .FirstOrDefaultAsync(m => m.Id == id);
        if (eventRegistration == null)
        {
            return NotFound();
        }

        return View(eventRegistration);
    }

    // POST: EventRegistrations/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var eventRegistration = await _context.EventRegistrations.FindAsync(id);
        if (eventRegistration != null)
        {
            _context.EventRegistrations.Remove(eventRegistration);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (EventRegistrationExists(eventRegistration.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", eventRegistration);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool EventRegistrationExists(int? id)
    {
        return _context.EventRegistrations.Any(e => e.Id == id);
    }
}
