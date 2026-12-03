using System.Security.Claims;
using System.Threading.RateLimiting;
using Escape_room.Data;
using Escape_room.Security;
using Escape_room.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Local secrets live next to README (git-ignored), not in %APPDATA%\UserSecrets.
builder.Configuration.AddJsonFile(Path.Combine(builder.Environment.ContentRootPath, "..", "secrets.json"), optional: true);

// Kerberos (GSS) encryption is off: Supabase doesn't use it, and slim Docker images don't ship its library.
var connectionString = new NpgsqlConnectionStringBuilder(
    builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found."))
    { GssEncryptionMode = GssEncryptionMode.Disable }.ConnectionString;
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// With SMTP set up, new accounts must confirm their email (Identity only sends password resets to
// confirmed addresses). Without it the site still works, just without confirmation or password reset.
var emailEnabled = SmtpEmailSender.IsConfigured(builder.Configuration);
if (emailEnabled) builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = emailEnabled;
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddRoles<IdentityRole>()
    .AddSignInManager<LockoutSignInManager>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Role changes and "log out everywhere" take effect within 5 minutes.
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(5));

builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "__Host-escape.auth";
    o.Cookie.HttpOnly = true;
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
});

builder.Services.AddAntiforgery(o =>
{
    o.Cookie.Name = "__Host-escape.af";
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Strict;
});

// Every page needs a logged-in user unless it says [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

// Limits form posts (login, register, answers) per IP to slow down brute force and spam.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        HttpMethods.IsGet(ctx.Request.Method)
            ? RateLimitPartition.GetNoLimiter("get")
            : RateLimitPartition.GetFixedWindowLimiter(
                ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1) }));

    // Extra limit per account for uploads and creating content, so one user cannot flood the storage.
    o.AddPolicy(RateLimits.Uploads, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(10) }));
});

builder.Services.AddScoped<QuestRemover>();
builder.Services.AddScoped<ImageStorage>();
builder.Services.AddScoped<RemoteImageFetcher>();
builder.Services.AddHttpClient(RemoteImageFetcher.ClientName, c =>
    {
        c.Timeout = TimeSpan.FromSeconds(10);
        c.DefaultRequestHeaders.UserAgent.ParseAdd("EscapeRoom-ImageFetcher/1.0");
    })
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        AllowAutoRedirect = true,
        MaxAutomaticRedirections = 3,
        UseCookies = false,
        UseProxy = false,
        ConnectCallback = RemoteImageFetcher.ConnectToPublicAddressAsync,
    });
builder.Services.AddHealthChecks();

// Cookie encryption keys live in the database, so restarts and redeploys don't log players out.
builder.Services.AddDataProtection().PersistKeysToDbContext<ApplicationDbContext>().SetApplicationName("EscapeRoom");

// Hosts like Render or Railway put a proxy in front of the app. Only when "Proxy:Trusted" is true do we
// believe its X-Forwarded-* headers; otherwise anyone could fake their IP and dodge the rate limits.
var behindProxy = builder.Configuration.GetValue<bool>("Proxy:Trusted");
if (behindProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.ForwardLimit = 1;
        o.KnownIPNetworks.Clear();
        o.KnownProxies.Clear();
    });
}

var app = builder.Build();

if (behindProxy) app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.Use(async (ctx, next) =>
{
    var h = ctx.Response.Headers;
    // The site uses no JavaScript, so scripts are blocked entirely.
    h.ContentSecurityPolicy = "default-src 'self'; script-src 'none'; style-src 'self'; style-src-attr 'unsafe-inline'; " +
                              "img-src 'self' data:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
    h.XContentTypeOptions = "nosniff";
    h.XFrameOptions = "DENY";
    h["Referrer-Policy"] = "no-referrer";
    h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";
    h["Cross-Origin-Opener-Policy"] = "same-origin";
    await next();
});

// Behind a hosting proxy, HTTPS is enforced by the proxy itself.
if (!behindProxy) app.UseHttpsRedirection();
// Fixed culture so numbers like 12.5 parse the same on any server.
app.UseRequestLocalization("en-US");
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapHealthChecks("/health").AllowAnonymous();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Quests}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

await IdentitySeeder.SeedAsync(app.Services, app.Configuration);
await ImageCleanup.RunAsync(app.Services);

app.Run();
