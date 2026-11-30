# Kiến trúc dự kiến

## Cập nhật đến ngày 5

API đã kết nối PostgreSQL qua `Support.Infrastructure`, có Identity/cookie/CSRF, tạo và tra cứu ticket theo quyền. Tạo ticket lưu history và outbox trong một transaction. Có migration, seed và giao diện cơ bản. Xem [ERD hiện tại](database.md) và [kiểm chứng](verification-day5.md). Publisher/Worker/Notification consumer và PATCH status vẫn chưa triển khai.

Phần “Hiện trạng ngày 1” bên dưới được giữ làm lịch sử; sơ đồ kiến trúc đích vẫn là hướng thực hiện cho các mốc còn lại.

## Hiện trạng ngày 1

Ba tiến trình có thể khởi động độc lập. Support API phục vụ trang tĩnh và endpoint thông tin dự án. Worker chỉ chờ hủy, chưa consume. Notifications có Hub rỗng. Domain/Contracts mới có enum và bản nháp sự kiện. Chưa có truy cập database, publisher, outbox hoặc luồng ticket.

## Kiến trúc đích

```mermaid
flowchart LR
  C[Client] --> A[Support API]
  A --> D[(PostgreSQL: Tickets + History + Outbox)]
  P[Outbox publisher] --> D
  P --> Q[RabbitMQ]
  Q --> W[Assignment Worker]
  W --> D
  Q --> N[Notification Service]
  N -->|SignalR| C
```

Đề bài thể hiện luồng phân phối Client → API → RabbitMQ → Worker → Database. Thiết kế đề xuất lưu New tại API để người dùng tra cứu ngay, rồi xử lý phân công bất đồng bộ đúng luồng RabbitMQ → Worker. Notification Service host SignalR Hub riêng. Cần đối chiếu với giảng viên nếu yêu cầu Hub bắt buộc nằm trong API hoặc chỉ Worker được ghi database.

## Luồng tạo và phân công

1. API xác thực, kiểm tra dữ liệu; transaction lưu Ticket(New), History và Outbox(TicketCreatedV1).
2. Publisher đọc Outbox, publish persistent message lên durable queue và chờ publisher confirm; chỉ sau đó đánh dấu đã gửi. Retry có thể tạo message lặp.
3. Worker consume bằng manual acknowledgement, kiểm tra EventId; transaction gán nhóm, đổi Assigned, ghi History, ProcessedMessages và Outbox(TicketChangedV1).
4. ACK sau khi transaction commit. Duplicate EventId được xử lý như đã hoàn tất. Retry có giới hạn và dead-letter queue cho lỗi không phục hồi.
5. Notification Service consume sự kiện và gửi đến người dùng/nhóm được xác thực. Không cho client tự khai userId để tham gia nhóm.
6. Thay đổi trạng thái/người xử lý từ API cũng lưu Outbox trong cùng transaction.

Đây là cơ chế at-least-once cộng xử lý idempotent; không tuyên bố exactly-once. SignalR không phải nơi lưu trạng thái; khi client mất kết nối, API/database là nguồn để tải lại. Version trên ticket/sự kiện dùng xử lý thông báo đến sai thứ tự và cập nhật đồng thời.

## Mô hình dữ liệu dự kiến

| Bảng | Trường chính |
| --- | --- |
| Users | Id, Email, DisplayName, thông tin xác thực và vai trò |
| Teams | Id, Name, Category |
| TeamMembers | TeamId, UserId; khóa duy nhất cặp |
| Tickets | Id, Code, RequesterId, Title, Description, Category, Priority, Status, TeamId?, AssigneeId?, Version, CreatedAt, UpdatedAt |
| TicketHistory | Id, TicketId, ActorId?, ActorType, Action, OldStatus?, NewStatus?, OldTeamId?, NewTeamId?, OldAssigneeId?, NewAssigneeId?, OccurredAt |
| OutboxMessages | Id/EventId, Type, Payload, OccurredAt, PublishedAt?, Attempts, NextAttemptAt? |
| ProcessedMessages | ConsumerName, EventId, ProcessedAt; khóa duy nhất cặp |

Index dự kiến: RequesterId+CreatedAt, TeamId+Status+CreatedAt, TicketId+OccurredAt cho lịch sử; các trường khóa ngoại có ràng buộc. Phân trang và sắp xếp ổn định bằng CreatedAt + Id.

## Ranh giới triển khai

Một PostgreSQL dùng chung trong đồ án để giảm vận hành; ba tiến trình tách biệt. Không xem đây là microservices hoàn chỉnh có database riêng. Trang tĩnh hiện tại giảm bước cài đặt; giao diện nghiệp vụ sẽ phát triển dần theo API. Xác thực và phân quyền phải được bổ sung trước khi có dữ liệu khách hàng và phát thông báo thật.

## Tài liệu tham khảo

- [SignalR Hubs — Microsoft](https://learn.microsoft.com/en-us/aspnet/core/signalr/hubs?view=aspnetcore-10.0)
- [Consumer acknowledgements và publisher confirms — RabbitMQ](https://www.rabbitmq.com/docs/confirms)
- [Reliability — RabbitMQ](https://www.rabbitmq.com/docs/reliability)

Các cơ chế trong kiến trúc đích là kế hoạch, không phải tính năng đã triển khai ngày 1.
