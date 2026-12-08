using Masterpice;
using Masterpice.Data;
using Microsoft.AspNetCore.Authentication;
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
builder.Services.AddControllersWithViews();
builder.Services.AddScoped<CheckoutPricing>();
builder.Services.AddHttpClient<StripeSandbox>(client => client.Timeout = TimeSpan.FromSeconds(12))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SaeiMember", policy => policy.RequireAuthenticatedUser()
        .RequireAssertion(context => SaeiPageAccess.RoleFor(context.User) == SaeiPageAccess.Member));
    options.AddPolicy("SaeiCompany", policy => policy.RequireAuthenticatedUser()
        .RequireAssertion(context => SaeiPageAccess.RoleFor(context.User) == SaeiPageAccess.Company));
});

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

        if (SaeiPageAccess.RoleFor(context.User) != requiredRole)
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

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
