using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace Masterpice;

public sealed class AccountMail(IConfiguration configuration, IWebHostEnvironment environment) : IEmailSender
{
    public async Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        var options = configuration.GetSection("AccountMail");
        using var mail = new MailMessage
        {
            From = new MailAddress(options["From"] ?? throw new InvalidOperationException("AccountMail:From is missing.")),
            Subject = subject, Body = htmlMessage, IsBodyHtml = true
        };
        mail.To.Add(new MailAddress(email));
        using var client = new SmtpClient();
        if (environment.IsDevelopment() && options["Mode"] == "Pickup")
        {
            var path = Path.Combine(environment.ContentRootPath, "App_Data", "LocalMail");
            Directory.CreateDirectory(path);
            client.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
            client.PickupDirectoryLocation = path;
        }
        else
        {
            client.Host = options["Host"] ?? throw new InvalidOperationException("AccountMail:Host is missing.");
            client.Port = options.GetValue("Port", 587);
            client.EnableSsl = true;
            client.UseDefaultCredentials = false;
            client.Credentials = new NetworkCredential(options["Username"], options["Password"]);
        }
        await client.SendMailAsync(mail);
    }
}
