using System.Net.Mail;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Masterpice.Services;

/// <summary>Sends the account confirmation link. A mail failure is reported, not thrown, because the account is already saved.</summary>
public sealed class ConfirmationMail(UserManager<IdentityUser> users, IEmailSender<IdentityUser> sender, ILogger<ConfirmationMail> logger)
{
    public async Task<bool> Send(IdentityUser user, Func<string, string?> linkFor)
    {
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(await users.GenerateEmailConfirmationTokenAsync(user)));
        var link = linkFor(code) ?? throw new InvalidOperationException("The confirmation route is unavailable.");
        try
        {
            await sender.SendConfirmationLinkAsync(user, user.Email!, HtmlEncoder.Default.Encode(link));
            return true;
        }
        catch (SmtpException error)
        {
            // Avoid exposing the recipient or the link in application logs.
            logger.LogWarning("Account confirmation email delivery failed with SMTP status {Status}.", error.StatusCode);
            return false;
        }
    }
}
