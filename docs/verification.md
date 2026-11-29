# Kiểm chứng ngày 1 — 29/11/2026

Phạm vi: người dùng mở trang khởi đầu → JavaScript gọi `/api/project` → API trả metadata → UI hiển thị trạng thái kết nối. Ba tiến trình và SignalR được kiểm tra riêng. Không có thao tác database hoặc xử lý ticket ở mốc này.

| Kiểm tra | Kết quả | Bằng chứng |
| --- | --- | --- |
| Build 5 project .NET 10 | Đạt | Build succeeded, 0 warnings, 0 errors; SDK 10.0.403 |
| Support API / Worker / Notifications | Đạt | HTTP `/health` trả đúng service và stage foundation |
| Trang, JavaScript và CSS | Đạt | HTTP 200; có trang tiếng Việt và script kết nối |
| API metadata | Đạt | `ticketWorkflowImplemented=false` |
| SignalR negotiate | Đạt | Có connectionToken và transport WebSockets |
| Browser: trang và nút kiểm tra lại | Đạt | UI hiển thị “Đã kết nối · Ngày 1 — Bộ khung dự án” sau click |
| Browser console | Đạt ở lần kiểm tra | Không ghi nhận error trong tab |
| JavaScript syntax | Đạt | `node --check src/Support.Api/wwwroot/app.js` |
| Compose cấu hình | Đạt | `docker compose --env-file .env.example config --quiet` |
| PostgreSQL/RabbitMQ thực chạy | Chưa kiểm tra | Docker daemon chưa chạy; ứng dụng chưa tích hợp |
| Ticket, phân quyền, lịch sử, thông báo nghiệp vụ | Chưa triển khai | Dành cho các mốc tiếp theo |
| CI GitHub | Chưa kích hoạt | Phiên OAuth thiếu scope workflow; cấu hình được lưu dưới dạng file mẫu trong docs |

## Lệnh đã dùng

```sh
dotnet build CustomerSupport.slnx --disable-build-servers -m:1 -p:UseSharedCompilation=false
python3 scripts/smoke.py
docker compose --env-file .env.example config --quiet
node --check src/Support.Api/wwwroot/app.js
```

Môi trường thực thi ban đầu chặn mở cổng localhost; smoke test đã chạy lại ngoài giới hạn đó và thành công. Build dùng một tiến trình, tắt compiler server để tránh giới hạn môi trường. Đây không phải lỗi nghiệp vụ.

Kết quả smoke: 3 liveness checks + trang/assets/metadata + SignalR negotiation đều PASS. Script dừng các tiến trình thử nghiệm khi kết thúc. Chưa kiểm thử WebSocket trao đổi sự kiện, giao diện mobile, mất kết nối hay khả năng chịu tải; không suy rộng kết quả negotiation thành realtime nghiệp vụ đã hoạt động.
