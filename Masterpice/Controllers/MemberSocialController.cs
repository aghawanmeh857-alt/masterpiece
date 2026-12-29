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
public sealed class MemberSocialController(ApplicationDbContext db, SaeiNotifications notifications, MemberChats chats) : Controller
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

    [HttpGet("search")]
    public async Task<IActionResult> Search(string? q, CancellationToken cancellation)
    {
        var term = MemberHandles.Normalize(q).Trim();
        if (term.Length is < 2 or > 80) return Json(Array.Empty<MemberCard>());
        var handlesOnly = q!.TrimStart().StartsWith('@');
        var matches = await Members()
            .Where(m => m.Id != Me && ((m.Handle != null && m.Handle.StartsWith(term)) ||
                (!handlesOnly && m.Display != null && (m.Display.StartsWith(term) || m.Display.Contains(" " + term)))))
            .OrderByDescending(m => m.Handle == term)
            .ThenByDescending(m => m.Display == term)
            .ThenByDescending(m => m.Handle != null && m.Handle.StartsWith(term))
            .ThenBy(m => m.Display).ThenBy(m => m.Id)
            .Take(20).ToListAsync(cancellation);
        var cards = matches.Select(Card).ToList();
        if (MemberHandles.ReservedPrefix.StartsWith(term) || term.StartsWith(MemberHandles.ReservedPrefix))
        {
            var legacyIds = db.Database.SqlQuery<string>($"""
                SELECT Id AS Value FROM AspNetUsers
                WHERE LOWER(LEFT(CONVERT(varchar(64), HASHBYTES('SHA2_256', Id), 2), 32)) LIKE
                    {term[ Math.Min(term.Length, MemberHandles.ReservedPrefix.Length).. ] + "%"}
                """);
            if (term.Skip(MemberHandles.ReservedPrefix.Length).All(char.IsAsciiHexDigit))
            {
                var legacy = await Members().Where(m => m.Id != Me && m.Handle == null && legacyIds.Contains(m.Id))
                    .OrderBy(m => m.Id).Take(20).ToListAsync(cancellation);
                cards.AddRange(legacy.Select(Card));
            }
        }
        return Json(cards.DistinctBy(m => m.Id).Take(20));
    }

    [HttpGet("inbox")]
    public async Task<IActionResult> Inbox(CancellationToken cancellation)
    {
        var peers = await db.Chats.AsNoTracking()
            .Where(row => row.FirstUserId == Me || row.SecondUserId == Me)
            .OrderByDescending(row => row.Messages.Max(message => (int?)message.Id))
            .Select(row => row.FirstUserId == Me ? row.SecondUserId : row.FirstUserId)
            .Take(80).ToListAsync(cancellation);
        var members = await Members().Where(m => peers.Contains(m.Id)).ToDictionaryAsync(m => m.Id, cancellation);
        var cards = members.ToDictionary(row => row.Key, row => Card(row.Value));
        foreach (var company in await CompanyPeers(peers, cancellation)) cards.TryAdd(company.Id, company);
        return Json(peers.Distinct().Where(cards.ContainsKey).Select(id => cards[id]));
    }

    [HttpGet("thread")]
    public async Task<IActionResult> Thread(string? recipient, CancellationToken cancellation)
    {
        if (string.IsNullOrEmpty(recipient) || recipient == Me) return NotFound();
        var member = await Member(recipient, cancellation) ?? (await CompanyPeers([recipient], cancellation)).FirstOrDefault();
        if (member == null) return NotFound();
        var messages = await db.ChatMessages.AsNoTracking()
            .Where(row => (row.Chat.FirstUserId == Me && row.Chat.SecondUserId == recipient)
                || (row.Chat.SecondUserId == Me && row.Chat.FirstUserId == recipient))
            .Where(row => (row.SenderUserId == Me || row.SenderUserId == recipient) && (row.MessageType == "Text" || row.MessageType == MemberChats.Interview))
            .OrderByDescending(row => row.Id).Take(100)
            .Select(row => new { row.Id, text = row.MessageContent, mine = row.SenderUserId == Me, row.SentAt,
                interview = row.MessageType == MemberChats.Interview, link = row.MessageType == MemberChats.Interview ? row.CallRoomUrl : null }).ToListAsync(cancellation);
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

        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var chat = await chats.OpenAsync(Me, peer, cancellation);
        if (chat == null) return StatusCode(503);
        db.ChatMessages.Add(new ChatMessage { Chat = chat, SenderUserId = Me, MessageContent = message,
            MessageType = "Text", SentAt = DateTime.UtcNow });
        db.UserActivities.Add(new UserActivity { UserId = Me, ActivityType = "message",
            Chat = chat, Title = "إرسال رسالة", CreatedAt = DateTime.UtcNow });
        notifications.Add(peer, "رسالة جديدة", "وصلتك رسالة خاصة على سعي.",
            $"saei/Account/Messages/messages.html?recipient={Uri.EscapeDataString(Me)}");
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return NoContent();
    }

    /// <summary>What a member shares with other members. Email, phone, CV and location stay private.</summary>
    [HttpGet("profile")]
    public async Task<IActionResult> PublicProfile(string? user, CancellationToken cancellation)
    {
        if (string.IsNullOrWhiteSpace(user) || await Member(user, cancellation) is not { } member) return NotFound();
        var details = await db.MemberProfiles.AsNoTracking().Where(row => row.UserId == user)
            .Select(row => new { row.Profession, row.Bio, row.Skills, row.PortfolioUrl, row.Availability })
            .SingleOrDefaultAsync(cancellation);
        var projects = await db.Projects.AsNoTracking().Where(row => row.OwnerUserId == user && row.Status == "Published" &&
                row.Title != null && (row.Deadline == null || row.Deadline >= OpportunityClock.Today))
            .OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id).Take(30)
            .Select(row => new { row.Id, row.Title }).ToListAsync(cancellation);
        return Json(new
        {
            member.Id, member.Name, member.Username, member.Avatar, member.Following, mine = user == Me,
            role = details?.Profession ?? "", bio = details?.Bio ?? "", skills = details?.Skills ?? "",
            portfolioUrl = details?.PortfolioUrl ?? "", availability = details?.Availability ?? "متاح للعمل الحر",
            followers = await db.UserFollows.CountAsync(row => row.FollowedUserId == user, cancellation), projects
        });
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
            db.UserActivities.Add(new UserActivity { UserId = Me, ActivityType = "follow",
                Title = "متابعة حساب", CreatedAt = DateTime.UtcNow });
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

    private sealed class DirectoryEntry
    {
        public required string Id { get; init; }
        public string? Display { get; init; }
        public string? Handle { get; init; }
        public string? Avatar { get; init; }
        public bool Following { get; init; }
    }

    private IQueryable<DirectoryEntry> Members() =>
        db.Users.AsNoTracking().Where(row => row.EmailConfirmed &&
            !db.UserRoles.Any(link => link.UserId == row.Id &&
                db.Roles.Any(role => role.Id == link.RoleId && (role.NormalizedName == "ADMIN" || role.NormalizedName == "COMPANY"))))
            .Select(row => new DirectoryEntry
            {
                Id = row.Id,
                Display = db.UserClaims.Where(c => c.UserId == row.Id && c.ClaimType == SaeiPageAccess.DisplayNameClaim)
                    .OrderBy(c => c.Id).Select(c => c.ClaimValue).FirstOrDefault(),
                Handle = db.UserClaims.Where(c => c.UserId == row.Id && c.ClaimType == MemberHandles.ClaimType)
                    .OrderBy(c => c.Id).Select(c => c.ClaimValue).FirstOrDefault(),
                Avatar = db.UserClaims.Where(c => c.UserId == row.Id && c.ClaimType == MemberProfileController.AvatarClaim)
                    .Select(c => c.ClaimValue).FirstOrDefault(),
                Following = db.UserFollows.Any(f => f.FollowerUserId == Me && f.FollowedUserId == row.Id)
            });

    private static MemberCard Card(DirectoryEntry member)
    {
        var username = member.Handle ?? DefaultHandle(member.Id);
        return new MemberCard(member.Id, member.Display ?? username, username, member.Following, member.Avatar);
    }

    private async Task<MemberCard?> Member(string id, CancellationToken cancellation)
    {
        var member = await Members().FirstOrDefaultAsync(m => m.Id == id, cancellation);
        return member == null ? null : Card(member);
    }

    // A company appears only to a member it already wrote to. It is not in the member search and cannot be written to.
    private async Task<List<MemberCard>> CompanyPeers(List<string> ids, CancellationToken cancellation)
    {
        var rows = await db.Companies.AsNoTracking().Where(row => ids.Contains(row.OwnerUserId) &&
                db.ChatMessages.Any(message => message.SenderUserId == row.OwnerUserId &&
                    (message.Chat.FirstUserId == Me || message.Chat.SecondUserId == Me)))
            .OrderBy(row => row.Id).Select(row => new { row.OwnerUserId, row.Name, row.LogoUrl }).ToListAsync(cancellation);
        return rows.DistinctBy(row => row.OwnerUserId)
            .Select(row => new MemberCard(row.OwnerUserId, row.Name ?? "شركة", "", false, row.LogoUrl, true)).ToList();
    }

    private static string DefaultHandle(string id) =>
        MemberHandles.ReservedPrefix + Convert.ToHexString(SHA256.HashData(Encoding.Unicode.GetBytes(id)))[..32].ToLowerInvariant();
    public sealed record HandleInput(string? Username);
    public sealed record MessageInput(string? Recipient, string? Text);
    public sealed record FollowInput(string? Recipient, bool Following);
    private sealed record MemberCard(string Id, string Name, string Username, bool Following, string? Avatar, bool Company = false);
}
