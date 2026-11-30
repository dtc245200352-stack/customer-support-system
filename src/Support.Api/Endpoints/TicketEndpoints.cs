using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Support.Contracts;
using Support.Domain;
using Support.Infrastructure;

namespace Support.Api.Endpoints;

public static class TicketEndpoints
{
    private static readonly JsonSerializerOptions EventJson = new(JsonSerializerDefaults.Web)
    { Converters = { new JsonStringEnumConverter(allowIntegerValues: false) } };

    public sealed record CreateTicketRequest(string? Title, string? Description, string? Category, string? Priority);

    public static void MapTicketEndpoints(this WebApplication app)
    {
        app.MapPost("/tickets", Create).RequireAuthorization(p => p.RequireRole(Roles.Customer));
        app.MapGet("/tickets", (HttpContext ctx, SupportDbContext db, CancellationToken ct) =>
            List(ctx, db, null, ct)).RequireAuthorization();
        app.MapGet("/users/{userId:guid}/tickets", (Guid userId, HttpContext ctx, SupportDbContext db, CancellationToken ct) =>
            List(ctx, db, userId, ct)).RequireAuthorization();
        app.MapGet("/tickets/{id:guid}", async (Guid id, HttpContext ctx, SupportDbContext db, CancellationToken ct) => {
            var ticket = await Visible(db, ctx.User).SingleOrDefaultAsync(t => t.Id == id, ct);
            return ticket is null ? NotFound() : Results.Ok(ticket);
        }).RequireAuthorization();
        app.MapGet("/tickets/{id:guid}/history", async (Guid id, HttpContext ctx, SupportDbContext db, CancellationToken ct) => {
            if (!await Visible(db, ctx.User).AnyAsync(t => t.Id == id, ct)) return NotFound();
            var history = await db.TicketHistory.AsNoTracking().Where(h => h.TicketId == id)
                .OrderBy(h => h.OccurredAt).ThenBy(h => h.Id).ToListAsync(ct);
            return Results.Ok(history);
        }).RequireAuthorization();
    }

    private static Guid UserId(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private static IResult NotFound() => ApiErrors.Problem(404, "Không tìm thấy yêu cầu.", "ticket_not_found");

    private static IQueryable<Ticket> Visible(SupportDbContext db, ClaimsPrincipal user)
    {
        var tickets = db.Tickets.AsNoTracking();
        var id = UserId(user);
        if (user.IsInRole(Roles.Admin)) return tickets;
        if (user.IsInRole(Roles.Agent))
            return tickets.Where(t => t.AssigneeId == id ||
                (t.TeamId != null && db.TeamMembers.Any(m => m.TeamId == t.TeamId && m.UserId == id)));
        if (user.IsInRole(Roles.Customer)) return tickets.Where(t => t.RequesterId == id);
        return tickets.Where(t => false);
    }

    private static bool ParseEnum<T>(string? value, out T parsed) where T : struct, Enum =>
        Enum.TryParse(value, ignoreCase: true, out parsed) && Enum.IsDefined(parsed) &&
        Enum.GetNames<T>().Any(n => string.Equals(n, value, StringComparison.OrdinalIgnoreCase));

    private static async Task<IResult> Create(CreateTicketRequest request, HttpContext ctx,
        SupportDbContext db, CancellationToken ct)
    {
        var title = request.Title?.Trim();
        var description = request.Description?.Trim();
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrEmpty(title) || title.Length is < 5 or > 200)
            errors["title"] = ["Tiêu đề phải có 5–200 ký tự."];
        if (string.IsNullOrEmpty(description) || description.Length is < 10 or > 5000)
            errors["description"] = ["Nội dung phải có 10–5000 ký tự."];
        if (!ParseEnum<TicketCategory>(request.Category, out var category))
            errors["category"] = ["Danh mục phải là Technical, Billing hoặc General."];
        if (!ParseEnum<TicketPriority>(request.Priority, out var priority))
            errors["priority"] = ["Ưu tiên phải là Low, Normal, High hoặc Urgent."];
        if (errors.Count > 0) return ApiErrors.Validation(errors);
        var now = DateTimeOffset.UtcNow;
        var ticket = new Ticket {
            RequesterId = UserId(ctx.User), Title = title!, Description = description!,
            Category = category, Priority = priority, CreatedAt = now, UpdatedAt = now
        };
        ticket.Code = $"TK-{ticket.Id:N}";
        var created = new TicketCreatedV1(Guid.NewGuid(), ticket.Id, ticket.RequesterId, category, priority, now);
        db.Tickets.Add(ticket);
        db.TicketHistory.Add(new() {
            TicketId = ticket.Id, ActorId = ticket.RequesterId,
            NewStatus = TicketStatus.New, OccurredAt = now
        });
        db.OutboxMessages.Add(new() {
            Id = created.EventId, Type = nameof(TicketCreatedV1), OccurredAt = now,
            Payload = JsonSerializer.Serialize(created, EventJson)
        });
        // EF SaveChanges wraps all three inserts in one database transaction.
        // The outbox publisher will be implemented at the day-six milestone.
        await db.SaveChangesAsync(ct);
        return Results.Created($"/tickets/{ticket.Id}", ticket);
    }

    private static async Task<IResult> List(HttpContext ctx, SupportDbContext db, Guid? requesterId, CancellationToken ct)
    {
        if (requesterId is not null && requesterId != UserId(ctx.User) && !ctx.User.IsInRole(Roles.Admin))
            return ApiErrors.Problem(403, "Không có quyền xem danh sách này.", "forbidden");
        var query = Visible(db, ctx.User);
        if (requesterId is not null) query = query.Where(t => t.RequesterId == requesterId);
        var values = ctx.Request.Query;
        var errors = new Dictionary<string, string[]>();
        var page = 1;
        var pageSize = 20;
        if (values.ContainsKey("page") && (!int.TryParse(values["page"], out page) || page is < 1 or > 1000000))
            errors["page"] = ["Trang phải từ 1 đến 1000000."];
        if (values.ContainsKey("pageSize") && (!int.TryParse(values["pageSize"], out pageSize) || pageSize is < 1 or > 100))
            errors["pageSize"] = ["Kích thước trang phải từ 1 đến 100."];
        if (values.ContainsKey("status")) {
            if (!ParseEnum<TicketStatus>(values["status"], out var status)) errors["status"] = ["Trạng thái không hợp lệ."];
            else query = query.Where(t => t.Status == status);
        }
        if (values.ContainsKey("priority")) {
            if (!ParseEnum<TicketPriority>(values["priority"], out var priority)) errors["priority"] = ["Ưu tiên không hợp lệ."];
            else query = query.Where(t => t.Priority == priority);
        }
        if (values.ContainsKey("category")) {
            if (!ParseEnum<TicketCategory>(values["category"], out var category)) errors["category"] = ["Danh mục không hợp lệ."];
            else query = query.Where(t => t.Category == category);
        }
        var search = values["search"].ToString().Trim();
        if (search.Length > 200) errors["search"] = ["Từ khóa tối đa 200 ký tự."];
        if (errors.Count > 0) return ApiErrors.Validation(errors);
        if (search.Length > 0) {
            var term = search.ToLowerInvariant();
            query = query.Where(t => t.Title.ToLower().Contains(term) || t.Code.ToLower().Contains(term));
        }
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return Results.Ok(new { items, page, pageSize, total });
    }
}
