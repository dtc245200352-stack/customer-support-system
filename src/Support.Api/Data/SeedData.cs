using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Support.Domain;
using Support.Infrastructure;

namespace Support.Api.Data;

public static class SeedData
{
    public static readonly Guid TechnicalTeam = Guid.Parse("10000000-0000-0000-0000-000000000001");
    public static readonly Guid BillingTeam = Guid.Parse("10000000-0000-0000-0000-000000000002");
    public static readonly Guid GeneralTeam = Guid.Parse("10000000-0000-0000-0000-000000000003");

    public static async Task InitializeReferenceData(IServiceProvider services)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in Roles.All) {
            if (!await roles.RoleExistsAsync(role)) Ensure(await roles.CreateAsync(new(role)));
        }
        var db = services.GetRequiredService<SupportDbContext>();
        foreach (var team in new[] {
            new Team { Id = TechnicalTeam, Name = "Kỹ thuật", Category = TicketCategory.Technical },
            new Team { Id = BillingTeam, Name = "Thanh toán", Category = TicketCategory.Billing },
            new Team { Id = GeneralTeam, Name = "Chăm sóc khách hàng", Category = TicketCategory.General }
        }) {
            if (!await db.Teams.AnyAsync(t => t.Id == team.Id)) db.Teams.Add(team);
        }
        await db.SaveChangesAsync();
    }

    public static async Task SeedDemo(IServiceProvider services, string? password)
    {
        if (password is null || password.Length is < 12 or > 128)
            throw new InvalidOperationException("Set Seed__Password to a local-only password (12–128 chars, upper/lowercase and digit). Do not commit it.");
        var db = services.GetRequiredService<SupportDbContext>();
        var users = services.GetRequiredService<UserManager<AppUser>>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var records = new[] {
            ("20000000-0000-0000-0000-000000000001", "alice@example.test", "Khách hàng An", Roles.Customer),
            ("20000000-0000-0000-0000-000000000002", "bob@example.test", "Khách hàng Bình", Roles.Customer),
            ("20000000-0000-0000-0000-000000000003", "tech@example.test", "Nhân viên Kỹ thuật", Roles.Agent),
            ("20000000-0000-0000-0000-000000000004", "billing@example.test", "Nhân viên Thanh toán", Roles.Agent),
            ("20000000-0000-0000-0000-000000000005", "admin@example.test", "Quản trị viên", Roles.Admin)
        };
        foreach (var (id, email, name, role) in records) {
            var user = await users.FindByEmailAsync(email);
            if (user is null) {
                user = new() { Id = Guid.Parse(id), UserName = email, Email = email, DisplayName = name };
                Ensure(await users.CreateAsync(user, password));
                Ensure(await users.AddToRoleAsync(user, role));
            } else if (user.Id != Guid.Parse(id) || !await users.IsInRoleAsync(user, role)) {
                throw new InvalidOperationException("Demo identity conflicts with an existing account; refusing to change its permissions.");
            }
        }
        var techId = Guid.Parse(records[2].Item1);
        var billingId = Guid.Parse(records[3].Item1);
        foreach (var (team, user) in new[] { (TechnicalTeam, techId), (BillingTeam, billingId) }) {
            if (!await db.TeamMembers.AnyAsync(m => m.TeamId == team && m.UserId == user))
                db.TeamMembers.Add(new() { TeamId = team, UserId = user });
        }
        var fixtures = new[] {
            ("30000000-0000-0000-0000-000000000001", records[0].Item1, "[Mẫu] Không đăng nhập được", TicketCategory.Technical, (Guid?)null),
            ("30000000-0000-0000-0000-000000000002", records[1].Item1, "[Mẫu] Cần kiểm tra hóa đơn", TicketCategory.Billing, (Guid?)null),
            ("30000000-0000-0000-0000-000000000003", records[0].Item1, "[Mẫu] Lỗi kết nối đã được gán nhóm", TicketCategory.Technical, (Guid?)TechnicalTeam),
            ("30000000-0000-0000-0000-000000000004", records[1].Item1, "[Mẫu] Hóa đơn đã được gán nhóm", TicketCategory.Billing, (Guid?)BillingTeam)
        };
        foreach (var (id, requester, title, category, team) in fixtures) {
            if (await db.Tickets.AnyAsync(t => t.Id == Guid.Parse(id))) continue;
            var ticket = new Ticket {
                Id = Guid.Parse(id), Code = "TK-" + Guid.Parse(id).ToString("N"),
                RequesterId = Guid.Parse(requester), Title = title,
                Description = "Dữ liệu mẫu phục vụ kiểm thử quyền truy cập; không phải kết quả chạy Worker.",
                Category = category, Priority = TicketPriority.Normal, TeamId = team,
                Status = team is null ? TicketStatus.New : TicketStatus.Assigned
            };
            db.Tickets.Add(ticket);
            db.TicketHistory.Add(new() {
                TicketId = ticket.Id, ActorType = "Seed", Action = "DemoSnapshot",
                NewStatus = ticket.Status, NewTeamId = team, OccurredAt = ticket.CreatedAt
            });
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Code)));
    }
}
