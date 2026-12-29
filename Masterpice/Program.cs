using Masterpice;
using Masterpice.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

var mailMode = builder.Configuration["AccountMail:Mode"];
if (mailMode == "Smtp" || (builder.Environment.IsDevelopment() && mailMode == "Pickup"))
{
    if (mailMode == "Smtp")
    {
        var host = builder.Configuration["AccountMail:PublicHost"];
        // Local development links use the current localhost address, including its port.
        if (!builder.Environment.IsDevelopment() || !string.IsNullOrWhiteSpace(host))
        {
            if (string.IsNullOrWhiteSpace(host) || Uri.CheckHostName(host) == UriHostNameType.Unknown)
                throw new InvalidOperationException("Configure AccountMail:PublicHost before enabling SMTP.");
            builder.Services.PostConfigure<Microsoft.AspNetCore.HostFiltering.HostFilteringOptions>(options =>
                options.AllowedHosts = new[] { host });
        }
    }
    builder.Services.AddTransient<Microsoft.AspNetCore.Identity.UI.Services.IEmailSender, Masterpice.AccountMail>();
}

builder.Services.ConfigureApplicationCookie(options =>
{
    var redirectToAccessDenied = options.Events.OnRedirectToAccessDenied;
    options.Events.OnRedirectToAccessDenied = context =>
    {
        var http = context.HttpContext;
        var request = http.Request;
        var wantsPage = request.GetTypedHeaders().Accept?.Any(item =>
            string.Equals(item.MediaType.Value, "text/html", StringComparison.OrdinalIgnoreCase) &&
            item.Quality.GetValueOrDefault(1) > 0) == true;

        if (HttpMethods.IsGet(request.Method) && wantsPage &&
            http.GetEndpoint()?.Metadata.GetMetadata<IDisableCookieRedirectMetadata>() == null &&
            request.Headers["X-Requested-With"] != "XMLHttpRequest")
        {
            return http.ChallengeAsync(IdentityConstants.ApplicationScheme);
        }

        return redirectToAccessDenied(context);
    };
});

builder.Services.AddControllersWithViews(options =>
    options.ModelMetadataDetailsProviders.Add(new AdminLabels()));
builder.Services.AddScoped<CheckoutPricing>();
builder.Services.AddSingleton<PublishedCovers>();
builder.Services.AddSingleton<ApplicationDocuments>();
builder.Services.AddSingleton<CompanyDocuments>();
builder.Services.AddScoped<ContentFiles>();
builder.Services.AddScoped<RemovalNotices>();
builder.Services.AddScoped<ContentRemoval>();
builder.Services.AddScoped<UserRemoval>();
builder.Services.AddScoped<Masterpice.Services.ConfirmationMail>();
// Sign a removed or locked account out soon after the change, on every device.
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(1));
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<Azure.Core.TokenCredential>(_ => new Azure.Identity.ChainedTokenCredential(
    new Azure.Identity.VisualStudioCredential(), new Azure.Identity.AzureCliCredential()));
builder.Services.AddHttpClient("MurshidSpeech")
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddSingleton<MurshidSpeech>();
builder.Services.AddSingleton<ResumeText>();
builder.Services.AddScoped<ProjectApplicantRanking>();
builder.Services.AddScoped<SaeiRecommendations>();
builder.Services.AddScoped<MurshidAccount>();
builder.Services.AddScoped<SaeiNotifications>();
builder.Services.AddSingleton<Masterpice.MeetingRooms>();
builder.Services.AddScoped<Masterpice.MemberChats>();
builder.Services.AddScoped<Masterpice.InterviewReminders>();
builder.Services.AddSingleton<LessonVideos>();
builder.Services.AddScoped<CheckoutFulfillment>();
builder.Services.AddScoped<PayPalConfirmation>();
builder.Services.AddHostedService<PayPalRecovery>();
builder.Services.AddHttpClient<PayPalSandbox>(client => client.Timeout = TimeSpan.FromSeconds(12))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SaeiMember", policy => policy.RequireAuthenticatedUser()
        .RequireAssertion(context => SaeiPageAccess.RoleFor(context.User) == SaeiPageAccess.Member));
    options.AddPolicy("SaeiCompany", policy => policy.RequireAuthenticatedUser()
        .RequireAssertion(context => SaeiPageAccess.RoleFor(context.User) == SaeiPageAccess.Company));
});

builder.Services.AddHttpClient<OllamaService>(client =>
{
    client.BaseAddress = new Uri("http://127.0.0.1:11434/");
    client.Timeout = TimeSpan.FromSeconds(60);
});

// Keep the same private storage root across runs and published builds.
var mediaRoot = builder.Configuration["Saei:MediaRoot"];
if (!string.IsNullOrWhiteSpace(mediaRoot))
{
    var root = Path.GetFullPath(mediaRoot, builder.Environment.ContentRootPath);
    var web = Path.GetFullPath(builder.Environment.WebRootPath ?? Path.Combine(builder.Environment.ContentRootPath, "wwwroot"));
    if (root.Equals(web, StringComparison.OrdinalIgnoreCase) ||
        root.StartsWith(web + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Saei:MediaRoot must be outside wwwroot.");
    foreach (var key in new[] { "PublishingCovers", "MemberDocuments", "ApplicationDocuments", "LessonVideos", "CompanyDocuments" })
        builder.Configuration[key + ":Directory"] ??= Path.Combine(root, key);
}

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();

app.Use(async (context, next) =>
{
    var requiredRole = SaeiPageAccess.RequiredRole(context.Request.Path, context.Request.Query);
    if (requiredRole != null)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            var destination = context.Request.PathBase + context.Request.Path + context.Request.QueryString;
            await context.ChallengeAsync(new AuthenticationProperties
            {
                RedirectUri = context.Request.PathBase + "/SaeiAccess/Start" +
                    QueryString.Create("next", destination)
            });
            return;
        }

        if (requiredRole != SaeiPageAccess.SignedIn && SaeiPageAccess.RoleFor(context.User) != requiredRole)
        {
            await context.ForbidAsync();
            return;
        }

        if (requiredRole == SaeiPageAccess.Admin &&
            context.Request.Path.Equals("/saei/Admin/dashboard.html", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.Redirect(context.Request.PathBase + "/Home/Management" + context.Request.QueryString);
            return;
        }
    }

    await next();
});

app.UseAuthorization();
app.UseWebSockets(new WebSocketOptions
{
    KeepAliveInterval = TimeSpan.FromSeconds(15), KeepAliveTimeout = TimeSpan.FromSeconds(20)
});

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// Load Murshid's language model with the site, so the first question is not the slow one.
app.Lifetime.ApplicationStarted.Register(() => _ = Task.Run(async () =>
{
    try { await app.Services.GetRequiredService<OllamaService>().WarmAsync(app.Lifetime.ApplicationStopping); }
    catch (Exception e) when (e is HttpRequestException or OperationCanceledException) { }
}));

app.Run();
