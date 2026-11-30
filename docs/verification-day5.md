# Kiểm chứng mốc ngày 2–5 — 30/11/2026

## Phạm vi

UI → đăng ký/đăng nhập → cookie + CSRF → API → PostgreSQL → danh sách/chi tiết/lịch sử. Chưa kiểm tra luồng RabbitMQ hoặc thông báo nghiệp vụ vì chưa triển khai.

## Môi trường và kết quả

- .NET SDK 10.0.403, Identity/EF Core 10.0.15, Npgsql EF 10.0.4.
- PostgreSQL 16.15 trên localhost, cluster riêng của đề tài; database phát triển và kiểm thử riêng. Docker daemon chưa chạy; Compose chỉ được xác thực cấu hình, không tuyên bố đã chạy container PostgreSQL 17.
- Build: 0 warnings, 0 errors, 6 project.
- Smoke: ba tiến trình, trang/assets/metadata và SignalR negotiate đều đạt; không suy rộng thành gửi thông báo nghiệp vụ.
- `dotnet list CustomerSupport.slnx package --vulnerable --include-transitive`: không có package bị báo lỗ hổng theo nguồn NuGet tại thời điểm kiểm tra.
- `docker compose --env-file .env.example config --quiet` và kiểm tra cú pháp JavaScript/Python đạt.
- `scripts/integration.py`: **51/51 kiểm tra đạt** qua HTTP và PostgreSQL thật.
- Migration/seed áp dụng được trên database mới, chạy hai lần không nhân bản.

## Các nhóm kiểm tra đã đạt

| Nhóm | Bằng chứng |
| --- | --- |
| Auth | Anonymous 401, sai mật khẩu 401, login tạo cookie HttpOnly/SameSite, role do server gán, logout xóa phiên |
| Validation | Title/description/enum/query sai trả 400; field role/requesterId/status thừa bị chặn; email trùng không phân biệt hoa thường |
| Phân quyền | Customer khác không xem chi tiết/lịch sử/count; Agent chỉ nhóm mình; Admin đọc toàn bộ |
| Lọc/phân trang | Search + status + priority; pageSize giới hạn; trang sau hết dữ liệu rỗng |
| Persistence | POST 201 + Location; đọc lại đúng; history Created và đúng 1 outbox chờ; ticket và session còn sau restart API |
| Atomicity | Trigger test làm insert outbox thất bại; API 500 an toàn có traceId; cả ticket và history rollback; trigger được gỡ trong finally |
| Bảo vệ tài khoản | Password lưu hash; CSRF cho login và tạo ticket; khóa sau 5 lần sai; giới hạn request trả 429 |

## Kiểm tra trình duyệt thực tế

Trên `/desk.html`: đăng ký tài khoản test → đăng nhập → màn hình rỗng → tạo yêu cầu → thấy chi tiết/lịch sử Created → tải lại trang vẫn thấy yêu cầu → lọc không có kết quả → đăng xuất quay về form. Console không ghi nhận lỗi trong lần kiểm tra. Ticket thử mang tiêu đề “Kiểm thử giao diện ngày 5”, lưu trong database phát triển để minh họa.

Giao diện có CSS cho màn hình hẹp, nhưng chưa thực hiện kiểm tra riêng trên thiết bị di động thực.

## Lệnh tái kiểm tra

```sh
dotnet build CustomerSupport.slnx
python3 scripts/smoke.py
python3 scripts/integration.py
```

Nếu psql không nằm trong PATH, đặt biến `PSQL` trỏ đến executable. Database test phải tồn tại, khác database phát triển, có hậu tố `_tests`. Thông tin kết nối từ `.env` hoặc môi trường. Test tạo dữ liệu giả mới mỗi lần và không xóa database.

## Giới hạn

Chưa test chịu tải, reset/xác minh email, deploy Production, queue, Worker, realtime nghiệp vụ hoặc cập nhật trạng thái. Đây là xác nhận hoàn thành mốc ngày 5, không xác nhận toàn bộ hệ thống sẵn sàng vận hành thực tế. CI GitHub chưa kích hoạt; kết quả trên là local.
