# Tiến độ thực tế

## 29/11/2026 — mốc ngày 1

Đã tạo solution, ba tiến trình scaffold, trang khởi đầu, tài liệu và repository công khai. Commit `40ca979`. Build/smoke đạt; cấu hình CI lưu dưới dạng file mẫu do phiên OAuth thiếu workflow scope.

## 30/11/2026 — hoàn thành gộp mốc ngày 2–5

Thực hiện theo yêu cầu làm tiếp đến hết ngày 5. Ngày tháng ở kế hoạch 21 ngày là lịch dự kiến; không tạo commit lùi ngày để giả lập tiến độ.

| Mốc | Kết quả | Bằng chứng |
| --- | --- | --- |
| Ngày 2: ERD, database, migration, quyết định auth | Hoàn thành | Identity + Tickets/Teams/History/Outbox; migration áp dụng trên hai database mới |
| Ngày 3: tạo ticket và validation | Hoàn thành | POST 201; validation/overposting; transaction rollback có kiểm tra |
| Ngày 4: danh sách, chi tiết, lọc, phân trang | Hoàn thành | Owner/team/admin scope; chặn truy cập chéo qua ID, history và list |
| Ngày 5: vai trò, tài khoản và dữ liệu mẫu | Hoàn thành | Customer/Agent/Admin; 5 tài khoản seed; login/logout/CSRF/lockout |
| Bổ sung để dùng thử | Hoàn thành | Giao diện cơ bản tạo tài khoản, gửi/xem yêu cầu và lịch sử |

51 kiểm tra tích hợp đã đạt trên PostgreSQL 16.15; kiểm tra luồng thật qua trình duyệt đã đạt. Không có dữ liệu thật của khách hàng. Seed Assigned chỉ là snapshot phục vụ kiểm thử quyền.

## Còn lại từ ngày 6

- Publisher outbox, RabbitMQ, retry và publisher confirms.
- Worker phân công; consume idempotent/ACK/DLQ.
- PATCH trạng thái + optimistic concurrency + lịch sử thay đổi.
- Sự kiện thay đổi và SignalR đúng người, reconnect.
- Hoàn thiện giao diện nhân viên/quản trị, kiểm thử tổng thể, báo cáo/slide.
- CI đang là file mẫu; cần quyền workflow trước khi kích hoạt.
