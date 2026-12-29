using System.Security.Claims;
using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

// A company writes only to people who applied for its jobs and training. Earlier chats stay readable.
[Authorize(Policy = "SaeiCompany")]
[Route("company-messages")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CompanyMessagesController(ApplicationDbContext db, MemberChats chats) : Controller
{
    private string Me => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("inbox")]
    public async Task<IActionResult> Inbox(CancellationToken cancellation)
    {
        var talked = await db.Chats.AsNoTracking().Where(row => row.FirstUserId == Me || row.SecondUserId == Me)
            .Select(row => new { Peer = row.FirstUserId == Me ? row.SecondUserId : row.FirstUserId,
                Last = row.Messages.Max(message => (int?)message.Id) ?? 0 })
            .OrderByDescending(row => row.Last).Take(100).ToListAsync(cancellation);
        var applicants = await Applicants().Take(300).ToListAsync(cancellation);
        var ids = talked.Select(row => row.Peer).Concat(applicants.Select(row => row.UserId)).Distinct().ToList();
        var cards = await Cards(ids, cancellation);
        var allowed = applicants.Select(row => row.UserId).ToHashSet();
        return Json(ids.Where(cards.ContainsKey).Select(id => cards[id] with
        {
            CanSend = allowed.Contains(id), Started = talked.Any(row => row.Peer == id)
        }));
    }

    [HttpGet("thread")]
    public async Task<IActionResult> Thread(string? recipient, CancellationToken cancellation)
    {
        if (string.IsNullOrEmpty(recipient) || recipient == Me) return NotFound();
        var canSend = await chats.AppliedAsync(recipient, Me, cancellation);
        var messages = await chats.ReadAsync(Me, recipient, cancellation);
        if (!canSend && messages.Count == 0) return NotFound();
        return (await Cards([recipient], cancellation)).TryGetValue(recipient, out var member)
            ? Json(new { member = member with { CanSend = canSend, Started = messages.Count > 0 }, messages })
            : NotFound();
    }

    [HttpPost("send")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(8192)]
    public async Task<IActionResult> Send([FromBody] MemberSocialController.MessageInput? input, CancellationToken cancellation)
    {
        var text = input?.Text?.Trim();
        var peer = input?.Recipient;
        if (text == null || text.Length is < 1 or > 1000 || string.IsNullOrWhiteSpace(peer) || peer == Me)
            return BadRequest(new { error = "اكتب رسالة من 1 إلى 1000 حرف." });
        if (!await chats.AppliedAsync(peer, Me, cancellation)) return NotFound();
        var name = await db.OwnedCompanies(Me).Select(row => row.Name).FirstOrDefaultAsync(cancellation);
        return await chats.SendAsync(Me, peer, text, $"وصلتك رسالة من {name ?? "شركة"} على سعي.",
            SaeiNotifications.MemberChatLink(Me), cancellation) ? NoContent() : StatusCode(503);
    }

    private sealed record Applicant(string UserId, DateTime? AppliedAt);

    private IQueryable<Applicant> Applicants() =>
        db.JobApplications.AsNoTracking().Where(row => row.Job.Company.OwnerUserId == Me)
            .Select(row => new { row.UserId, row.AppliedAt })
            .Concat(db.InternshipApplications.AsNoTracking().Where(row => row.Internship.Company.OwnerUserId == Me)
                .Select(row => new { row.UserId, row.AppliedAt }))
            .GroupBy(row => row.UserId).OrderByDescending(group => group.Max(row => row.AppliedAt)).Select(group => new Applicant(group.Key, group.Max(row => row.AppliedAt)));

    private async Task<Dictionary<string, PeerCard>> Cards(List<string> ids, CancellationToken cancellation)
    {
        var rows = await db.Users.AsNoTracking().Where(row => ids.Contains(row.Id)).Select(row => new
        {
            row.Id,
            Display = db.UserClaims.Where(c => c.UserId == row.Id && c.ClaimType == SaeiPageAccess.DisplayNameClaim)
                .OrderBy(c => c.Id).Select(c => c.ClaimValue).FirstOrDefault(),
            Applied = db.JobApplications.Where(a => a.UserId == row.Id && a.Job.Company.OwnerUserId == Me).Select(a => a.FullName).FirstOrDefault()
                ?? db.InternshipApplications.Where(a => a.UserId == row.Id && a.Internship.Company.OwnerUserId == Me).Select(a => a.FullName).FirstOrDefault(),
            Avatar = db.UserClaims.Where(c => c.UserId == row.Id && c.ClaimType == MemberProfileController.AvatarClaim)
                .OrderByDescending(c => c.Id).Select(c => c.ClaimValue).FirstOrDefault()
        }).ToListAsync(cancellation);
        return rows.ToDictionary(row => row.Id, row => new PeerCard(row.Id, row.Applied ?? row.Display ?? "عضو في سعي", row.Avatar, false, false));
    }

    private sealed record PeerCard(string Id, string Name, string? Avatar, bool CanSend, bool Started);
}
