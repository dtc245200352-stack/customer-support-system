# API — trạng thái ngày 5

JSON dùng camelCase, enum dạng chuỗi; UUID và thời gian UTC ISO 8601. API chưa có phiên bản đường dẫn để giữ đúng đề. Ticket có mã `TK-` + UUID không dấu gạch.

## Xác thực và CSRF

Cookie Identity `Support.Session`, HttpOnly, SameSite=Strict; Secure bắt buộc khi không ở Development. Không dùng token trong localStorage. Cookie phiên có thời hạn ticket xác thực 8 giờ và sliding expiration; SecurityStamp kiểm tra trên mỗi request. Email chưa có quy trình xác minh/reset mật khẩu ở mốc này.

1. `GET /auth/csrf` lấy `{ "token": "..." }`, đồng thời giữ cookie antiforgery.
2. Mọi POST/PATCH/DELETE dùng cookie và header `X-CSRF-TOKEN`.
3. Sau đăng nhập/đăng xuất, lấy token mới vì danh tính đã thay đổi.
4. Frontend cùng origin; không bật CORS cho origin ngoài.

| Method | Endpoint | Request | Thành công |
| --- | --- | --- | --- |
| GET | /auth/csrf | Không | 200 token |
| POST | /auth/register | email, password, displayName | 201; tài khoản Customer; chưa tự đăng nhập |
| POST | /auth/login | email, password | 200 id/email/displayName/roles + cookie |
| POST | /auth/logout | `{}` + phiên đăng nhập | 204 |
| GET | /auth/me | Phiên đăng nhập | 200 id/email/displayName/roles |

Email tối đa 254, tên 2–100 ký tự. Mật khẩu 12–128 ký tự, có chữ hoa/thường/số. Năm lần sai khóa 15 phút. Login và register cùng giới hạn 30 request/phút/IP, trả 429 kèm Retry-After. Quyền Customer do server gán; client gửi thêm role/team/field không thuộc hợp đồng bị từ chối 400.

## Ticket

| Method | Endpoint | Quyền | Trạng thái |
| --- | --- | --- | --- |
| POST | /tickets | Customer | Đã có; 201 + Location |
| GET | /tickets | Customer: của mình; Agent: nhóm/được giao; Admin: tất cả | Đã có; 200 |
| GET | /tickets/{id} | Cùng phạm vi danh sách | Đã có; 200/404 |
| GET | /users/{userId}/tickets | Bản thân hoặc Admin, vẫn áp dụng phạm vi đọc | Đã có; 200/403 |
| GET | /tickets/{id}/history | Cùng phạm vi đọc ticket | Đã có; 200/404 |
| PATCH | /tickets/{id}/status | Nhân viên được phép/Admin | Chưa triển khai; mốc ngày 8 |

### Tạo

```json
{
  "title": "Không đăng nhập được",
  "description": "Hệ thống báo lỗi khi đăng nhập bằng email của tôi.",
  "category": "Technical",
  "priority": "Normal"
}
```

Title trim, 5–200 ký tự; description trim, 10–5000. Category: Technical/Billing/General; priority: Low/Normal/High/Urgent. Chấp nhận tên enum không phân biệt hoa thường, không chấp nhận số. Requester lấy từ phiên; client không được gửi requesterId, status, teamId hay assigneeId.

Kết quả gồm id, code, requesterId, title, description, category, priority, status=`New`, teamId/assigneeId=`null`, version=1, createdAt/updatedAt. Ghi ticket, history Created và outbox TicketCreatedV1 trong cùng transaction. Chưa publish message; không báo đã phân công.

### Danh sách

`GET /tickets?page=1&pageSize=20&status=New&priority=High&category=Technical&search=...`

- page: 1–1.000.000; pageSize: 1–100, mặc định 20.
- Search tiêu đề hoặc mã, không phân biệt hoa thường; tối đa 200 ký tự.
- Phạm vi quyền áp dụng **trước** lọc, đếm và phân trang.
- Sắp xếp createdAt giảm dần, rồi id giảm dần. Trang vượt dữ liệu trả items rỗng.

```json
{ "items": [], "page": 1, "pageSize": 20, "total": 0 }
```

### Lịch sử

Mảng theo occurredAt tăng dần rồi id. Hiện có `Created` từ API và `DemoSnapshot` từ seed. Các trường gồm ticketId, actorId/actorType, action, oldStatus/newStatus, nhóm/người xử lý trước-sau, occurredAt. Các sự kiện chuyển trạng thái sẽ bổ sung khi có Worker/status API.

## Lỗi

Problem Details gồm status, title, code, traceId; validation có thêm errors. 400 dữ liệu sai/CSRF; 401 chưa xác thực hoặc đăng nhập thất bại; 403 không có quyền thao tác; 404 ticket không tồn tại hoặc ngoài phạm vi; 429 vượt giới hạn; 500 lỗi nội bộ không trả stack trace. User listing của người khác trả 403 trước khi truy vấn. Endpoint không tồn tại vẫn dùng 404 mặc định của framework.

Payload JSON không hợp lệ và field thừa bị từ chối; kích thước request tối đa 32 KiB. Response tài khoản/ticket đặt Cache-Control: no-store.

## Hợp đồng dự kiến mốc ngày 8

`PATCH /tickets/{id}/status` nhận `{ "status": "InProgress", "version": 2 }`; kiểm tra quyền, state machine và optimistic concurrency, lưu lịch sử/outbox. Đây là thiết kế, chưa phải endpoint đang chạy.
