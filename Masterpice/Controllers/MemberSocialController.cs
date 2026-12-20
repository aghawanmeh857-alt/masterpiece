using System.Data;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[Authorize(Policy = "SaeiMember")]
[Route("social")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MemberSocialController(ApplicationDbContext db, SaeiNotifications notifications) : Controller
{
    private string Me => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("me")]
    public async Task<IActionResult> MyHandle(CancellationToken cancellation) =>
        Json(new { username = await Handles(Me).Select(row => row.ClaimValue).FirstOrDefaultAsync(cancellation) ?? DefaultHandle(Me) });

    [HttpPost("me")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(2048)]
    public async Task<IActionResult> SaveHandle([FromBody] HandleInput? input, CancellationToken cancellation)
    {
        var username = MemberHandles.Normalize(input?.Username);
        if (!MemberHandles.IsValid(username)) return BadRequest(new { error = MemberHandles.InvalidMessage });

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellation);
        if (!await MemberHandles.TryLock(db, cancellation)) return StatusCode(503);
        if (await MemberHandles.IsTaken(db, username, Me, cancellation))
            return Conflict(new { error = MemberHandles.TakenMessage });
        var claim = await Handles(Me).FirstOrDefaultAsync(cancellation);
        if (claim == null) db.UserClaims.Add(new IdentityUserClaim<string> { UserId = Me, ClaimType = MemberHandles.ClaimType, ClaimValue = username });
        else claim.ClaimValue = username;
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Json(new { username });
    }

    [HttpGet("find")]
    public async Task<IActionResult> Find(string? username, CancellationToken cancellation)
    {
        var name = MemberHandles.Normalize(username);
        if (name.Length is < 3 or > 40) return NotFound();
        var userId = await db.UserClaims.Where(row => row.ClaimType == MemberHandles.ClaimType && row.ClaimValue == name)
            .Select(row => row.UserId).FirstOrDefaultAsync(cancellation);
        if (userId == null && name.StartsWith(MemberHandles.ReservedPrefix, StringComparison.Ordinal))
        {
            var hash = name[MemberHandles.ReservedPrefix.Length..];
            userId = await db.Users.FromSqlInterpolated($"""
                SELECT * FROM AspNetUsers
                WHERE LOWER(LEFT(CONVERT(varchar(64), HASHBYTES('SHA2_256', Id), 2), 32)) = {hash}
                """).Select(row => row.Id).FirstOrDefaultAsync(cancellation);
            if (userId != null && await Handles(userId).AnyAsync(cancellation)) return NotFound();
        }
        if (userId == null || userId == Me) return NotFound();
        var member = await Member(userId, cancellation);
        return member == null ? NotFound() : Json(member);
    }

    [HttpGet("inbox")]
    public async Task<IActionResult> Inbox(CancellationToken cancellation)
    {
        var peers = await db.Chats.AsNoTracking()
            .Where(row => row.FirstUserId == Me || row.SecondUserId == Me)
            .OrderByDescending(row => row.Messages.Max(message => (int?)message.Id))
            .Select(row => row.FirstUserId == Me ? row.SecondUserId : row.FirstUserId)
            .Take(80).ToListAsync(cancellation);
        var result = new List<MemberCard>();
        foreach (var peer in peers.Distinct())
        {
            var card = await Member(peer, cancellation);
            if (card != null) result.Add(card);
        }
        return Json(result);
    }

    [HttpGet("thread")]
    public async Task<IActionResult> Thread(string? recipient, CancellationToken cancellation)
    {
        if (string.IsNullOrEmpty(recipient) || recipient == Me) return NotFound();
        var member = await Member(recipient, cancellation);
        if (member == null) return NotFound();
        var messages = await db.ChatMessages.AsNoTracking()
            .Where(row => (row.Chat.FirstUserId == Me && row.Chat.SecondUserId == recipient)
                || (row.Chat.SecondUserId == Me && row.Chat.FirstUserId == recipient))
            .Where(row => (row.SenderUserId == Me || row.SenderUserId == recipient) && row.MessageType == "Text")
            .OrderByDescending(row => row.Id).Take(100)
            .Select(row => new { row.Id, text = row.MessageContent, mine = row.SenderUserId == Me, row.SentAt }).ToListAsync(cancellation);
        messages.Reverse();
        return Json(new { member, messages });
    }

    [HttpPost("send")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(8192)]
    public async Task<IActionResult> Send([FromBody] MessageInput? input, CancellationToken cancellation)
    {
        var message = input?.Text?.Trim();
        var peer = input?.Recipient;
        if (message == null || message.Length is < 1 or > 1000 || string.IsNullOrWhiteSpace(peer) || peer == Me)
            return BadRequest(new { error = "اكتب رسالة من 1 إلى 1000 حرف." });
        if (await Member(peer, cancellation) == null) return NotFound();

        var ordered = string.CompareOrdinal(Me, peer) < 0;
        var first = ordered ? Me : peer;
        var second = ordered ? peer : Me;
        var lockName = "SaeiChat:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(first + "\n" + second)));
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var result = await db.Database.SqlQuery<int>($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = {lockName},
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 3000;
            SELECT @result AS Value;
            """).ToListAsync(cancellation);
        if (result[0] < 0) return StatusCode(503);
        var chat = await db.Chats.Where(row => (row.FirstUserId == first && row.SecondUserId == second)
            || (row.FirstUserId == second && row.SecondUserId == first)).OrderBy(row => row.Id).FirstOrDefaultAsync(cancellation);
        if (chat == null)
        {
            chat = new Chat { FirstUserId = first, SecondUserId = second, CreatedAt = DateTime.UtcNow };
            db.Chats.Add(chat);
        }
        db.ChatMessages.Add(new ChatMessage { Chat = chat, SenderUserId = Me, MessageContent = message,
            MessageType = "Text", SentAt = DateTime.UtcNow });
        notifications.Add(peer, "رسالة جديدة", "وصلتك رسالة خاصة على سعي.",
            $"saei/Account/Messages/messages.html?recipient={Uri.EscapeDataString(Me)}");
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return NoContent();
    }

    [HttpPost("follow")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(2048)]
    public async Task<IActionResult> Follow([FromBody] FollowInput? input, CancellationToken cancellation)
    {
        var peer = input?.Recipient;
        if (string.IsNullOrWhiteSpace(peer) || peer == Me || await Member(peer, cancellation) == null) return NotFound();
        var existing = db.UserFollows.Where(row => row.FollowerUserId == Me && row.FollowedUserId == peer);
        if (!input!.Following) await existing.ExecuteDeleteAsync(cancellation);
        else if (!await existing.AnyAsync(cancellation))
        {
            db.UserFollows.Add(new UserFollow { FollowerUserId = Me, FollowedUserId = peer, CreatedAt = DateTime.UtcNow });
            try { await db.SaveChangesAsync(cancellation); }
            catch (DbUpdateException error) when (error.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 }) { }
        }
        return Json(new { following = input.Following });
    }

    [HttpGet("projects")]
    public async Task<IActionResult> FollowingProjects(CancellationToken cancellation) =>
        Json(await db.Projects.AsNoTracking().Where(row => row.Status == "Published" && row.Title != null &&
                db.UserFollows.Any(follow => follow.FollowerUserId == Me && follow.FollowedUserId == row.OwnerUserId))
            .OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id).Take(50)
            .Select(row => new { row.Id, row.Title }).ToListAsync(cancellation));

    private IQueryable<IdentityUserClaim<string>> Handles(string userId) =>
        db.UserClaims.Where(row => row.UserId == userId && row.ClaimType == MemberHandles.ClaimType).OrderBy(row => row.Id);

    private async Task<MemberCard?> Member(string id, CancellationToken cancellation)
    {
        var member = await db.Users.AsNoTracking().Where(row => row.Id == id && row.EmailConfirmed &&
            !db.UserRoles.Any(link => link.UserId == row.Id &&
                db.Roles.Any(role => role.Id == link.RoleId && (role.NormalizedName == "ADMIN" || role.NormalizedName == "COMPANY"))))
            .Select(row => new
            {
                row.Id,
                Display = db.UserClaims.Where(claim => claim.UserId == row.Id && claim.ClaimType == SaeiPageAccess.DisplayNameClaim)
                    .Select(claim => claim.ClaimValue).FirstOrDefault(),
                Handle = db.UserClaims.Where(claim => claim.UserId == row.Id && claim.ClaimType == MemberHandles.ClaimType)
                    .Select(claim => claim.ClaimValue).FirstOrDefault(),
                Following = db.UserFollows.Any(follow => follow.FollowerUserId == Me && follow.FollowedUserId == row.Id)
            }).FirstOrDefaultAsync(cancellation);
        if (member == null) return null;
        var username = member.Handle ?? DefaultHandle(member.Id);
        return new MemberCard(member.Id, member.Display ?? username, username, member.Following);
    }

    private static string DefaultHandle(string id) =>
        MemberHandles.ReservedPrefix + Convert.ToHexString(SHA256.HashData(Encoding.Unicode.GetBytes(id)))[..32].ToLowerInvariant();
    public sealed record HandleInput(string? Username);
    public sealed record MessageInput(string? Recipient, string? Text);
    public sealed record FollowInput(string? Recipient, bool Following);
    private sealed record MemberCard(string Id, string Name, string Username, bool Following);
}
