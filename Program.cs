using DuanNet.Data;
using DuanNet.Hubs;
using DuanNet.Models;
using DuanNet.Options;
using DuanNet.Services;
using CloudinaryDotNet;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddResponseCompression(options => options.EnableForHttps = true);
builder.Services.AddSignalR();
builder.Services.AddDbContextPool<StoreDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IPasswordHasher<StaffUser>, PasswordHasher<StaffUser>>();
builder.Services.AddScoped<SignInService>();
builder.Services.AddScoped<ReportQueryService>();
builder.Services.Configure<AssistantOptions>(builder.Configuration.GetSection("Assistant"));
builder.Services.AddScoped<AssistantTools>();
builder.Services.AddHttpClient<AssistantService>(c => c.Timeout = TimeSpan.FromSeconds(60));
builder.Services.AddAntiforgery(o => o.HeaderName = "RequestVerificationToken");
builder.Services.AddSingleton<DeliveryAreaService>();
builder.Services.AddSingleton<IShipperLocationStore, ShipperLocationStore>();
builder.Services.AddScoped<IOrderStatusNotifier, OrderStatusNotifier>();
builder.Services.AddHttpClient("Telegram");
builder.Services.AddScoped<ITelegramNotificationService, TelegramNotificationService>();
builder.Services.AddHttpClient<IShippingService, GhnShippingService>();
builder.Services.Configure<GhnShippingOptions>(builder.Configuration.GetSection("Shipping:GHN"));
builder.Services.Configure<ShippingWebhookOptions>(builder.Configuration.GetSection("Shipping:Webhook"));
builder.Services.Configure<CloudinaryOptions>(builder.Configuration.GetSection("Cloudinary"));
builder.Services.Configure<ImageStorageOptions>(builder.Configuration.GetSection("ImageStorage"));
builder.Services.AddScoped<IImageService, ImageService>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Auth/Login";
        options.AccessDeniedPath = "/Auth/Denied";
        options.Cookie.Name = "DuanNet.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Events.OnValidatePrincipal = async context =>
        {
            var idValue = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(idValue, out var staffId))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<StoreDbContext>();
            var user = await db.StaffUsers.AsNoTracking()
                .Where(x => x.StaffUserId == staffId)
                .Select(x => new { x.FullName, x.Role, x.IsActive, x.ApprovalStatus, x.MustChangePassword })
                .SingleOrDefaultAsync(context.HttpContext.RequestAborted);
            if (user is null || !user.IsActive || user.ApprovalStatus != "Approved")
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            var identity = (ClaimsIdentity)context.Principal!.Identity!;
            var oldName = identity.FindFirst(ClaimTypes.Name)?.Value;
            var oldRole = identity.FindFirst(ClaimTypes.Role)?.Value;
            var changed = false;
            if (oldName != user.FullName || oldRole != user.Role)
            {
                if (oldName is not null) identity.RemoveClaim(identity.FindFirst(ClaimTypes.Name)!);
                if (oldRole is not null) identity.RemoveClaim(identity.FindFirst(ClaimTypes.Role)!);
                identity.AddClaim(new Claim(ClaimTypes.Name, user.FullName));
                identity.AddClaim(new Claim(ClaimTypes.Role, user.Role));
                changed = true;
            }
            var mustChangeClaim = identity.FindFirst("must_change_password");
            if (user.MustChangePassword && mustChangeClaim is null)
            {
                identity.AddClaim(new Claim("must_change_password", "true"));
                changed = true;
            }
            else if (!user.MustChangePassword && mustChangeClaim is not null)
            {
                identity.RemoveClaim(mustChangeClaim);
                changed = true;
            }
            if (changed) context.ShouldRenew = true;
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync("Bạn thao tác quá nhanh. Vui lòng đợi rồi thử lại.", cancellationToken);
    };
    options.AddPolicy("qr-orders", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.AddPolicy("password-reset", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(10),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.AddPolicy("order-lookup", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

var app = builder.Build();

var forwardedHeadersOptions = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedHeadersOptions.KnownNetworks.Clear();
forwardedHeadersOptions.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeadersOptions);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

var uploadRootPath = app.Services.GetRequiredService<IOptions<ImageStorageOptions>>().Value.ResolveUploadRootPath();
Directory.CreateDirectory(uploadRootPath);

app.UseHttpsRedirection();
app.UseResponseCompression();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        ctx.Context.Response.Headers.CacheControl = "public,max-age=604800";
    }
});
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadRootPath),
    RequestPath = ImageStorageOptions.RequestPath,
    OnPrepareResponse = ctx =>
    {
        ctx.Context.Response.Headers.CacheControl = "public,max-age=2592000,immutable";
    }
});
app.UseRouting();
app.UseRateLimiter();
app.UseStatusCodePagesWithReExecute("/Home/StatusCode/{0}");
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    var mustChangePassword = context.User.Identity?.IsAuthenticated == true
        && context.User.HasClaim("must_change_password", "true");
    var allowed = context.Request.Path.StartsWithSegments("/Auth/ChangePassword", StringComparison.OrdinalIgnoreCase)
        || context.Request.Path.StartsWithSegments("/Auth/Logout", StringComparison.OrdinalIgnoreCase);
    if (mustChangePassword && !allowed)
    {
        context.Response.Redirect("/Auth/ChangePassword?required=1");
        return;
    }
    await next();
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapHub<OrderStatusHub>("/hubs/order-status");

await BootstrapAdmin.SeedAsync(app.Services, app.Configuration);

app.Run();
