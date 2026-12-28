using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace Masterpice.Areas.Identity.Pages.Account;

[AllowAnonymous]
public sealed class ForgotPasswordModel(
    UserManager<IdentityUser> users,
    IEmailSender sender,
    IConfiguration configuration,
    IWebHostEnvironment environment,
    ILogger<ForgotPasswordModel> logger) : PageModel
{
    public const string LocalLinkKey = "LocalPasswordResetLink";

    [BindProperty]
    public RecoveryInput Input { get; set; } = new();

    public sealed class RecoveryInput
    {
        [Required(ErrorMessage = "أدخل بريدك الإلكتروني.")]
        [EmailAddress(ErrorMessage = "أدخل بريدًا إلكترونيًا صحيحًا.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var mail = configuration.GetSection("AccountMail");
        var smtp = mail["Mode"] == "Smtp";
        var pickup = environment.IsDevelopment() && mail["Mode"] == "Pickup";
        var local = environment.IsDevelopment() && IsLocalRequest();
        // Without a mail service, the link can only be shown to the person using this development machine.
        var onScreen = !smtp && !pickup && local;
        var publicHost = mail["PublicHost"];
        if (!onScreen && ((!smtp && !pickup) || string.IsNullOrWhiteSpace(mail["From"]) ||
            (smtp && (string.IsNullOrWhiteSpace(mail["Host"]) || (string.IsNullOrWhiteSpace(publicHost) && !local)))))
        {
            ModelState.AddModelError(string.Empty, "إرسال رابط الاستعادة غير متاح حاليًا. حاول مرة أخرى لاحقًا.");
            return Page();
        }

        var email = Input.Email.Trim();
        var account = await users.FindByEmailAsync(email);

        // Keep the same response for unknown and unconfirmed addresses.
        if (account is not null && await users.IsEmailConfirmedAsync(account))
        {
            var token = await users.GeneratePasswordResetTokenAsync(account);
            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var link = Url.Page("./ResetPassword", pageHandler: null, values: new { code },
                protocol: smtp && !local ? "https" : Request.Scheme,
                host: smtp && !local ? publicHost : Request.Host.Value)
                ?? throw new InvalidOperationException("The password recovery route is unavailable.");

            if (onScreen)
            {
                // Administrator links are never displayed.
                if (!await users.IsInRoleAsync(account, "Admin")) TempData[LocalLinkKey] = link;
                return RedirectToPage("./ForgotPasswordConfirmation");
            }

            try
            {
                var encodedLink = HtmlEncoder.Default.Encode(link);
                await sender.SendEmailAsync(email, "سعي | Reset your password",
                    $"""
                    <p dir="rtl">اضغط على الرابط لتعيين كلمة مرور جديدة لحسابك في سعي.</p>
                    <p><a href="{encodedLink}">إعادة تعيين كلمة المرور / Reset password</a></p>
                    <p dir="rtl">إذا لم تطلب تغيير كلمة المرور، تجاهل هذه الرسالة.</p>
                    <p>If you did not request this change, ignore this email.</p>
                    """);
            }
            catch (SmtpException error)
            {
                // Avoid exposing the recipient or recovery link in application logs.
                logger.LogWarning("Password recovery email delivery failed with SMTP status {Status}.", error.StatusCode);
            }
        }

        return RedirectToPage("./ForgotPasswordConfirmation");
    }

    private bool IsLocalRequest()
    {
        var host = Request.Host.Host.Trim('[', ']');
        return HttpContext.Connection.RemoteIpAddress is { } address && IPAddress.IsLoopback(address) &&
            (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
             (IPAddress.TryParse(host, out var parsed) && IPAddress.IsLoopback(parsed)));
    }
}