using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class ChatsController : Controller
{
    private readonly ApplicationDbContext _context;

    public ChatsController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: Chats
    public async Task<IActionResult> Index()
    {
        return View(await _context.Chats.ToListAsync());
    }

    // GET: Chats/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var chat = await _context.Chats
            .FirstOrDefaultAsync(m => m.Id == id);
        if (chat == null)
        {
            return NotFound();
        }

        return View(chat);
    }

    // GET: Chats/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: Chats/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("FirstUserId,SecondUserId,ProjectId,CreatedAt")] Chat chat)
    {
        ModelState.Remove(nameof(Chat.FirstUser));
        ModelState.Remove(nameof(Chat.SecondUser));
        ModelState.Remove(nameof(Chat.Messages));
        ModelState.Remove(nameof(Chat.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Add(chat);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(chat);
    }

    // GET: Chats/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var chat = await _context.Chats.FindAsync(id);
        if (chat == null)
        {
            return NotFound();
        }
        return View(chat);
    }

    // POST: Chats/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,FirstUserId,SecondUserId,ProjectId,CreatedAt")] Chat chat)
    {
        if (id != chat.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(Chat.FirstUser));
        ModelState.Remove(nameof(Chat.SecondUser));
        ModelState.Remove(nameof(Chat.Messages));
        ModelState.Remove(nameof(Chat.Activities));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(chat);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ChatExists(chat.Id))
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
                return View(chat);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(chat);
    }

    // GET: Chats/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var chat = await _context.Chats
            .FirstOrDefaultAsync(m => m.Id == id);
        if (chat == null)
        {
            return NotFound();
        }

        return View(chat);
    }

    // POST: Chats/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var chat = await _context.Chats.FindAsync(id);
        if (chat != null)
        {
            _context.Chats.Remove(chat);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (ChatExists(chat.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", chat);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool ChatExists(int? id)
    {
        return _context.Chats.Any(e => e.Id == id);
    }
}
