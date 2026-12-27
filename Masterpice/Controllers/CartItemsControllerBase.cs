using System.Security.Claims;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

public abstract class CartItemsControllerBase : Controller
{
    private readonly ApplicationDbContext _context;

    private readonly bool _manageAllCarts;

    protected CartItemsControllerBase(ApplicationDbContext context, bool manageAllCarts)
    {
        _context = context;
        _manageAllCarts = manageAllCarts;
    }

    public async Task<IActionResult> Index()
    {
        return View("~/Views/CartItems/Index.cshtml", await VisibleCartItems().ToListAsync());
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var cartitem = await VisibleCartItems().FirstOrDefaultAsync(item => item.Id == id);
        if (cartitem == null) return NotFound();
        return View("~/Views/CartItems/Details.cshtml", cartitem);
    }

    public IActionResult Create()
    {
        return View("~/Views/CartItems/Create.cshtml");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("UserId,CourseId,EventId,InternshipId,AddedAt")] CartItem cartitem)
    {
        ModelState.Remove(nameof(CartItem.User));
        if (!_manageAllCarts)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Forbid();

            cartitem.UserId = userId;
            cartitem.AddedAt = DateTime.UtcNow;
            ModelState.Remove(nameof(CartItem.UserId));
            ModelState.Remove(nameof(CartItem.AddedAt));
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.CartItems.Add(cartitem);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "Select an existing user and item.");
            }
        }

        return View("~/Views/CartItems/Create.cshtml", cartitem);
    }

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var cartitem = await VisibleCartItems().FirstOrDefaultAsync(item => item.Id == id);
        if (cartitem == null) return NotFound();
        return View("~/Views/CartItems/Edit.cshtml", cartitem);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,UserId,CourseId,EventId,InternshipId,AddedAt")] CartItem cartitem)
    {
        if (id == null || id != cartitem.Id) return NotFound();

        var existing = await VisibleCartItems().FirstOrDefaultAsync(item => item.Id == id);
        if (existing == null) return NotFound();

        ModelState.Remove(nameof(CartItem.User));
        if (!_manageAllCarts)
        {
            ModelState.Remove(nameof(CartItem.UserId));
            ModelState.Remove(nameof(CartItem.AddedAt));
        }

        if (ModelState.IsValid)
        {
            existing.CourseId = cartitem.CourseId;
            existing.EventId = cartitem.EventId;
            existing.InternshipId = cartitem.InternshipId;

            if (_manageAllCarts)
            {
                existing.UserId = cartitem.UserId;
                existing.AddedAt = cartitem.AddedAt;
            }

            try
            {
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await VisibleCartItems().AnyAsync(item => item.Id == id)) return NotFound();
                throw;
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "Select an existing user and item.");
            }
        }

        return View("~/Views/CartItems/Edit.cshtml", cartitem);
    }

    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var cartitem = await VisibleCartItems().FirstOrDefaultAsync(item => item.Id == id);
        if (cartitem == null) return NotFound();
        return View("~/Views/CartItems/Delete.cshtml", cartitem);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null) return NotFound();

        var cartitem = await VisibleCartItems().FirstOrDefaultAsync(item => item.Id == id);
        if (cartitem == null) return NotFound();

        _context.CartItems.Remove(cartitem);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (await VisibleCartItems().AnyAsync(item => item.Id == id)) throw;
        }

        return RedirectToAction(nameof(Index));
    }

    private IQueryable<CartItem> VisibleCartItems()
    {
        if (_manageAllCarts) return _context.CartItems;

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return _context.CartItems.Where(item => item.UserId == userId);
    }
}
