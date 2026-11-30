using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Support.Infrastructure;

namespace Support.Api.Endpoints;

public static class AuthEndpoints
{
    public sealed record RegisterRequest(string? Email, string? Password, string? DisplayName);
    public sealed record LoginRequest(string? Email, string? Password);

    public static void MapAuthEndpoints(this WebApplication app)
    {
        var auth = app.MapGroup("/auth");
        auth.MapGet("/csrf", (IAntiforgery antiforgery, HttpContext ctx) => {
            ctx.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { token = antiforgery.GetAndStoreTokens(ctx).RequestToken });
        });
        auth.MapPost("/register", Register).RequireRateLimiting("auth");
        auth.MapPost("/login", Login).RequireRateLimiting("auth");
        auth.MapPost("/logout", async (SignInManager<AppUser> signIn) => {
            await signIn.SignOutAsync();
            return Results.NoContent();
        }).RequireAuthorization();
        auth.MapGet("/me", async (HttpContext ctx, UserManager<AppUser> users) => {
            var user = await users.GetUserAsync(ctx.User);
            if (user is null) return Results.Unauthorized();
            return Results.Ok(new { user.Id, user.Email, user.DisplayName, roles = await users.GetRolesAsync(user) });
        }).RequireAuthorization();
    }

    private static async Task<IResult> Register(RegisterRequest request, UserManager<AppUser> users,
        SupportDbContext db, CancellationToken ct)
    {
        var email = request.Email?.Trim();
        var displayName = request.DisplayName?.Trim();
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrEmpty(email) || email.Length > 254 || !new EmailAddressAttribute().IsValid(email))
            errors["email"] = ["Email không hợp lệ."];
        if (string.IsNullOrEmpty(displayName) || displayName.Length is < 2 or > 100)
            errors["displayName"] = ["Tên hiển thị phải có 2–100 ký tự."];
        if (request.Password is null || request.Password.Length is < 12 or > 128)
            errors["password"] = ["Mật khẩu phải có 12–128 ký tự, gồm chữ hoa, chữ thường và số."];
        if (errors.Count > 0) return ApiErrors.Validation(errors);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var user = new AppUser { Id = Guid.NewGuid(), UserName = email, Email = email, DisplayName = displayName! };
        try
        {
            var created = await users.CreateAsync(user, request.Password!);
            if (!created.Succeeded)
                return ApiErrors.Validation(new() { ["account"] = created.Errors.Select(e => e.Code).ToArray() });
            // Public registration never accepts a role/team from the client.
            var role = await users.AddToRoleAsync(user, Roles.Customer);
            if (!role.Succeeded) throw new InvalidOperationException("Customer role is not initialized. Run --migrate first.");
            await transaction.CommitAsync(ct);
            return Results.Created("/auth/me", new { user.Id, user.Email, user.DisplayName, role = Roles.Customer });
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return ApiErrors.Problem(409, "Không thể tạo tài khoản với email này.", "account_conflict");
        }
    }

    private static async Task<IResult> Login(LoginRequest request, UserManager<AppUser> users,
        SignInManager<AppUser> signIn)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || request.Email.Length > 254 ||
            string.IsNullOrEmpty(request.Password) || request.Password.Length > 128)
            return ApiErrors.Problem(400, "Email hoặc mật khẩu không hợp lệ.", "invalid_credentials_input");
        var user = await users.FindByEmailAsync(request.Email.Trim());
        var result = user is null ? SignInResult.Failed
            : await signIn.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);
        if (!result.Succeeded)
            return ApiErrors.Problem(401, "Không thể đăng nhập. Kiểm tra tài khoản hoặc thử lại sau.", "login_failed");
        return Results.Ok(new { user!.Id, user.Email, user.DisplayName, roles = await users.GetRolesAsync(user) });
    }
}
