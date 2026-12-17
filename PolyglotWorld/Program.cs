using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using PolyglotWorld.Data;

var builder = WebApplication.CreateBuilder(args);

// Session-based TempData (used to carry the quiz result to the result page)
builder.Services.AddControllersWithViews().AddSessionStateTempDataProvider();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Manual cookie authentication (no ASP.NET Core Identity)
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;

        // A blocked or deleted account is logged out on its very next click
        options.Events.OnValidatePrincipal = async context =>
        {
            var idText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var stillAllowed = false;

            if (int.TryParse(idText, out var userId))
            {
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                stillAllowed = await db.Users.AsNoTracking().AnyAsync(u => u.Id == userId && !u.IsBlocked);
            }

            if (!stillAllowed)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };

        // Send people to the login page that matches the area they tried to open
        options.Events.OnRedirectToLogin = context =>
        {
            var path = context.Request.Path.Value ?? "";
            string[] adminAreas = { "/StatsAdmin", "/UsersAdmin", "/VipAdmin", "/ShopAdmin", "/SupportAdmin", "/ReportsAdmin", "/FaqAdmin", "/Languages" };
            string[] staffAreas = { "/Courses", "/Lessons", "/Questions" };

            var target = adminAreas.Any(a => path.StartsWith(a, StringComparison.OrdinalIgnoreCase)) ? "/Account/AdminLogin"
                       : staffAreas.Any(a => path.StartsWith(a, StringComparison.OrdinalIgnoreCase)) ? "/Account/EducatorLogin"
                       : "/Account/Login";

            var returnUrl = Uri.EscapeDataString(context.Request.Path + context.Request.QueryString);
            context.Response.Redirect($"{target}?ReturnUrl={returnUrl}");
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSignalR();   // live connection used by group calls
builder.Services.AddScoped<PolyglotWorld.Services.Localizer>();
builder.Services.AddHostedService<PolyglotWorld.Services.VipExpiryService>();
builder.Services.AddScoped<PolyglotWorld.Services.IEmailSender, PolyglotWorld.Services.SmtpEmailSender>();
builder.Services.AddScoped<PolyglotWorld.Services.EmailCodeService>();
builder.Services.AddScoped<PolyglotWorld.Services.LanguageAccessService>();   // 1 language at a time (VIP: 2)
builder.Services.AddSingleton<PolyglotWorld.Services.EmailQueue>();
builder.Services.AddSingleton<PolyglotWorld.Services.IEmailQueue>(sp => sp.GetRequiredService<PolyglotWorld.Services.EmailQueue>());
builder.Services.AddHostedService<PolyglotWorld.Services.EmailQueueService>();
builder.Services.AddScoped<PolyglotWorld.Services.INotifier, PolyglotWorld.Services.EmailNotifier>();

var app = builder.Build();

// The EF tools (Add-Migration) build the app but must not touch the database
var runningUnderEfTools = Assembly.GetEntryAssembly()?.GetName().Name?.StartsWith("ef", StringComparison.OrdinalIgnoreCase) == true;

if (!runningUnderEfTools)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    if (!db.Database.GetMigrations().Any())
    {
        throw new InvalidOperationException(
            "No migrations found. Open Tools > NuGet Package Manager > Package Manager Console and run:  Add-Migration InitialCreate");
    }

    db.Database.Migrate();   // creates the database, or adds any new tables
    db.BackfillPublicIds();  // old users get their random ID
    DbSeeder.Seed(db);       // starter data
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<PolyglotWorld.Hubs.CallHub>("/hubs/call");

app.Run();
