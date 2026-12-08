using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class OrderItemsController : Controller
{
    private readonly ApplicationDbContext _context;

    public OrderItemsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: OrderItems
    public async Task<IActionResult> Index()
    {
        return View(await _context.OrderItems.ToListAsync());
    }

    // GET: OrderItems/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var orderItem = await _context.OrderItems
            .FirstOrDefaultAsync(m => m.Id == id);
        if (orderItem == null)
        {
            return NotFound();
        }

        return View(orderItem);
    }

    // GET: OrderItems/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: OrderItems/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("OrderId,CourseId,EventId,InternshipId,Title,Price")] OrderItem orderItem)
    {
        ModelState.Remove(nameof(OrderItem.Order));
        ModelState.Remove(nameof(OrderItem.CourseEnrollments));
        ModelState.Remove(nameof(OrderItem.InternshipApplications));
        ModelState.Remove(nameof(OrderItem.EventRegistrations));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Add(orderItem);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(orderItem);
    }

    // GET: OrderItems/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var orderItem = await _context.OrderItems.FindAsync(id);
        if (orderItem == null)
        {
            return NotFound();
        }
        return View(orderItem);
    }

    // POST: OrderItems/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,OrderId,CourseId,EventId,InternshipId,Title,Price")] OrderItem orderItem)
    {
        if (id != orderItem.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(OrderItem.Order));
        ModelState.Remove(nameof(OrderItem.CourseEnrollments));
        ModelState.Remove(nameof(OrderItem.InternshipApplications));
        ModelState.Remove(nameof(OrderItem.EventRegistrations));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(orderItem);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!OrderItemExists(orderItem.Id))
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
                return View(orderItem);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(orderItem);
    }

    // GET: OrderItems/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var orderItem = await _context.OrderItems
            .FirstOrDefaultAsync(m => m.Id == id);
        if (orderItem == null)
        {
            return NotFound();
        }

        return View(orderItem);
    }

    // POST: OrderItems/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var orderItem = await _context.OrderItems.FindAsync(id);
        if (orderItem != null)
        {
            _context.OrderItems.Remove(orderItem);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (OrderItemExists(orderItem.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", orderItem);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool OrderItemExists(int? id)
    {
        return _context.OrderItems.Any(e => e.Id == id);
    }
}
