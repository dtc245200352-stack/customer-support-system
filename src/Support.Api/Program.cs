using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Support.Api.Data;
using Support.Api.Endpoints;
using Support.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var connection = builder.Configuration.GetConnectionString("Support")
    ?? throw new InvalidOperationException("Set ConnectionStrings__Support. See README and scripts/run.py.");
builder.Services.AddDbContext<SupportDbContext>(o => o.UseNpgsql(connection));
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
    ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);
builder.Services.ConfigureHttpJsonOptions(o => {
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    o.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
});
builder.Services.AddIdentity<AppUser, IdentityRole<Guid>>(o => {
    o.User.RequireUniqueEmail = true;
    o.Password.RequiredLength = 12;
    o.Password.RequireNonAlphanumeric = false;
    o.Lockout.MaxFailedAccessAttempts = 5;
    o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
}).AddEntityFrameworkStores<SupportDbContext>().AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(o => {
    o.Cookie.Name = "Support.Session";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
    o.Events.OnRedirectToLogin = ctx => ApiErrors.Problem(401, "Cần đăng nhập.", "unauthorized").ExecuteAsync(ctx.HttpContext);
    o.Events.OnRedirectToAccessDenied = ctx => ApiErrors.Problem(403, "Không có quyền truy cập.", "forbidden").ExecuteAsync(ctx.HttpContext);
});
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
var keyPath = builder.Configuration["DataProtection:KeyPath"] ?? Path.Combine(builder.Environment.ContentRootPath, "artifacts", "keys");
Directory.CreateDirectory(keyPath);
builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keyPath)).SetApplicationName("Support.Api");
builder.Services.AddAuthorization();
builder.Services.AddAntiforgery(o => {
    o.HeaderName = "X-CSRF-TOKEN";
    o.Cookie.Name = "Support.Csrf";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
});
builder.Services.AddRateLimiter(o => {
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.OnRejected = async (ctx, ct) => {
        ctx.HttpContext.Response.Headers.RetryAfter = "60";
        await ApiErrors.Problem(429, "Quá nhiều lần thử. Vui lòng thử lại sau.", "rate_limited").ExecuteAsync(ctx.HttpContext);
    };
});
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 32 * 1024);

var app = builder.Build();
if (args.Contains("--migrate") || args.Contains("--seed"))
{
    using var scope = app.Services.CreateScope();
    if (args.Contains("--migrate")) {
        await scope.ServiceProvider.GetRequiredService<SupportDbContext>().Database.MigrateAsync();
        await SeedData.InitializeReferenceData(scope.ServiceProvider);
    }
    if (args.Contains("--seed")) {
        if (!app.Environment.IsDevelopment()) throw new InvalidOperationException("Demo seeding is allowed only in Development.");
        await SeedData.SeedDemo(scope.ServiceProvider, builder.Configuration["Seed:Password"]);
    }
    return;
}
app.UseExceptionHandler();
if (!app.Environment.IsDevelopment()) { app.UseHsts(); app.UseHttpsRedirection(); }
app.Use(async (ctx, next) => {
    ctx.Response.Headers.XContentTypeOptions = "nosniff";
    ctx.Response.Headers["Referrer-Policy"] = "same-origin";
    ctx.Response.Headers["Content-Security-Policy"] = "default-src 'self'; script-src 'self'; style-src 'self'; connect-src 'self'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    if (ctx.Request.Path.StartsWithSegments("/auth") || ctx.Request.Path.StartsWithSegments("/tickets") || ctx.Request.Path.StartsWithSegments("/users"))
        ctx.Response.Headers.CacheControl = "no-store";
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.Use(async (ctx, next) => {
    if (!HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method) && !HttpMethods.IsOptions(ctx.Request.Method)) {
        try { await ctx.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(ctx); }
        catch (AntiforgeryValidationException) {
            await ApiErrors.Problem(400, "Phiên xác thực yêu cầu không hợp lệ. Lấy lại CSRF token.", "invalid_csrf").ExecuteAsync(ctx);
            return;
        }
    }
    await next();
});
app.MapGet("/health", () => Results.Ok(new { service = "Support.Api", status = "alive", stage = "day5", messagingConnected = false }));
app.MapGet("/health/ready", async (SupportDbContext db, CancellationToken ct) => {
    try {
        return await db.Database.CanConnectAsync(ct) && !(await db.Database.GetPendingMigrationsAsync(ct)).Any()
            ? Results.Ok(new { status = "ready", database = "connected", stage = "day5" })
            : ApiErrors.Problem(503, "Database chưa sẵn sàng.", "database_unavailable");
    }
    catch (Exception) when (!ct.IsCancellationRequested) {
        return ApiErrors.Problem(503, "Database chưa sẵn sàng.", "database_unavailable");
    }
});
app.MapGet("/api/project", () => Results.Ok(new {
    name = "Hệ thống hỗ trợ yêu cầu khách hàng", milestone = "Ngày 5 — Database, tài khoản và API yêu cầu",
    ticketWorkflowImplemented = false, ticketCreateAndReadImplemented = true,
    nextStep = "RabbitMQ, outbox publisher và Worker phân công"
}));
app.MapAuthEndpoints();
app.MapTicketEndpoints();
app.Run();
