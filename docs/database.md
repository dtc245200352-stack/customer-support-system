# Database và quyết định ngày 2–5

EF Core 10 + Npgsql, PostgreSQL. Migration `InitialIdentityAndTickets` được lưu trong `Support.Infrastructure/Migrations`; không dùng EnsureCreated. API không tự sửa schema khi khởi động. CLI `--migrate` áp dụng migration và khởi tạo vai trò/nhóm; `--seed` tạo demo chỉ trong Development.

```mermaid
erDiagram
  AspNetUsers ||--o{ Tickets : requester
  AspNetUsers o|--o{ Tickets : assignee
  AspNetUsers ||--o{ TeamMembers : belongs
  Teams ||--o{ TeamMembers : contains
  Teams o|--o{ Tickets : handles
  Tickets ||--o{ TicketHistory : records
  AspNetUsers o|--o{ TicketHistory : actor
  AspNetUsers ||--o{ AspNetUserRoles : has
  AspNetRoles ||--o{ AspNetUserRoles : grants
  Tickets {
    uuid Id PK
    string Code UK
    uuid RequesterId FK
    string Title
    string Description
    string Category
    string Priority
    string Status
    uuid TeamId FK
    uuid AssigneeId FK
    bigint Version
    timestamptz CreatedAt
    timestamptz UpdatedAt
  }
  OutboxMessages {
    uuid Id PK
    string Type
    jsonb Payload
    timestamptz OccurredAt
    timestamptz PublishedAt
    int Attempts
    timestamptz NextAttemptAt
  }
  ProcessedMessages {
    string ConsumerName PK
    uuid EventId PK
    timestamptz ProcessedAt
  }
```

Outbox chưa có FK TicketId vì là envelope sự kiện tổng quát; TicketId nằm trong Payload. ProcessedMessages chưa được sử dụng cho tới mốc consumer.

- Identity quản lý hash, salt, security stamp, role và lockout. Email normalized có unique index, không lưu mật khẩu thuần.
- GUID làm ID; code dùng toàn bộ GUID để không phải phối hợp sequence khi phát triển nhiều tiến trình.
- FK người gửi, người nhận, nhóm, thành viên và lịch sử dùng Restrict để tránh xóa dây chuyền hồ sơ.
- Ticket có check constraint tập trạng thái/danh mục/ưu tiên, Version > 0; ticket khác New phải có nhóm hoặc người xử lý.
- Index cho requester+createdAt+id, team+status+createdAt+id, history ticketId+occurredAt+id; team category và code unique.
- Version được đánh dấu concurrency token, chưa có endpoint cập nhật nên kiểm thử xung đột sẽ làm ngày 8.
- Ticket, Created history và outbox cùng SaveChanges (transaction mặc định). Kiểm thử ép outbox thất bại đã xác nhận không còn ticket/lịch sử dở dang.
- Seed dùng transaction, ID cố định, không đổi quyền tài khoản trùng email khác ID; chạy lại không nhân bản hoặc reset mật khẩu. Snapshot demo không tạo sự kiện RabbitMQ giả.

## Quy tắc quyền đã chốt

Customer đọc ticket có RequesterId là chính mình. Agent đọc khi AssigneeId là chính mình hoặc TeamId thuộc TeamMembers của mình. Admin đọc tất cả. Tạo ticket chỉ Customer. API người dùng riêng chỉ chính người dùng hoặc Admin. Tất cả chi tiết/lịch sử/danh sách dùng cùng phạm vi đọc phía server.

## Thêm migration sau này

```sh
dotnet tool restore
dotnet ef migrations add TenThayDoi --project src/Support.Infrastructure --startup-project src/Support.Api
dotnet build CustomerSupport.slnx
python3 scripts/run.py migrate
```

Chỉ tạo migration khi model thực sự thay đổi; kiểm tra migration trước khi áp dụng. `Down` của migration đầu xóa toàn bộ bảng nên không rollback database chứa dữ liệu cần giữ.

Nguồn kỹ thuật: [Npgsql EF Core 10](https://www.npgsql.org/efcore/release-notes/10.0.html), [Identity configuration](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-10.0), [CSRF của ASP.NET Core](https://learn.microsoft.com/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0).
