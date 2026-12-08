using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Masterpice.Models;
using Masterpice.Data;

[Authorize(Roles = "Admin")]
public class ChatMessagesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ChatMessagesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: ChatMessages
    public async Task<IActionResult> Index()
    {
        return View(await _context.ChatMessages.ToListAsync());
    }

    // GET: ChatMessages/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var chatMessage = await _context.ChatMessages
            .FirstOrDefaultAsync(m => m.Id == id);
        if (chatMessage == null)
        {
            return NotFound();
        }

        return View(chatMessage);
    }

    // GET: ChatMessages/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: ChatMessages/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("ChatId,SenderUserId,MessageContent,AttachedFileUrl,MessageType,CallStatus,CallRoomUrl,CallTimeSeconds,SentAt,ReadAt")] ChatMessage chatMessage)
    {
        ModelState.Remove(nameof(ChatMessage.Chat));
        ModelState.Remove(nameof(ChatMessage.SenderUser));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Add(chatMessage);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 or 2601 or 2627 })
            {
                ModelState.AddModelError(string.Empty, "Check the related IDs and make sure this record does not already exist.");
            }
        }
        return View(chatMessage);
    }

    // GET: ChatMessages/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var chatMessage = await _context.ChatMessages.FindAsync(id);
        if (chatMessage == null)
        {
            return NotFound();
        }
        return View(chatMessage);
    }

    // POST: ChatMessages/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int? id, [Bind("Id,ChatId,SenderUserId,MessageContent,AttachedFileUrl,MessageType,CallStatus,CallRoomUrl,CallTimeSeconds,SentAt,ReadAt")] ChatMessage chatMessage)
    {
        if (id != chatMessage.Id)
        {
            return NotFound();
        }

        ModelState.Remove(nameof(ChatMessage.Chat));
        ModelState.Remove(nameof(ChatMessage.SenderUser));

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(chatMessage);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ChatMessageExists(chatMessage.Id))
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
                return View(chatMessage);
            }

            return RedirectToAction(nameof(Index));
        }
        return View(chatMessage);
    }

    // GET: ChatMessages/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var chatMessage = await _context.ChatMessages
            .FirstOrDefaultAsync(m => m.Id == id);
        if (chatMessage == null)
        {
            return NotFound();
        }

        return View(chatMessage);
    }

    // POST: ChatMessages/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var chatMessage = await _context.ChatMessages.FindAsync(id);
        if (chatMessage != null)
        {
            _context.ChatMessages.Remove(chatMessage);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (ChatMessageExists(chatMessage.Id))
                {
                    throw;
                }
            }
            catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
            {
                ModelState.AddModelError(string.Empty, "This record is still used by other records.");
                return View("Delete", chatMessage);
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private bool ChatMessageExists(int? id)
    {
        return _context.ChatMessages.Any(e => e.Id == id);
    }
}
