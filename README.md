# Hệ thống hỗ trợ yêu cầu khách hàng

Đề tài 07: tiếp nhận yêu cầu, phân công qua RabbitMQ và Worker, cập nhật trạng thái theo thời gian thực bằng SignalR, lưu lịch sử thay đổi.

**Mốc hiện tại: ngày 1 — bộ khung. Chưa phải ứng dụng xử lý yêu cầu hoàn chỉnh.**

## Đã có / chưa có

- [x] Solution .NET 10, tách API / Worker / Notifications / Domain / Contracts.
- [x] Trang khởi đầu tiếng Việt và kiểm tra kết nối API.
- [x] Endpoint liveness cho ba tiến trình, SignalR Hub có thể negotiate/kết nối.
- [x] Cấu hình Docker Compose cho PostgreSQL và RabbitMQ (chưa kết nối vào ứng dụng).
- [x] Tài liệu nghiệp vụ, kiến trúc, API dự kiến, kế hoạch 21 ngày.
- [x] Script smoke test và file mẫu workflow CI (chưa kích hoạt trên GitHub).
- [ ] Database schema/migrations và lưu yêu cầu thật.
- [ ] 5 API nghiệp vụ, đăng nhập và phân quyền.
- [ ] Publish/consume RabbitMQ, phân công tự động, outbox và chống xử lý trùng.
- [ ] Thông báo nghiệp vụ đúng người và lịch sử thay đổi.
- [ ] Giao diện nghiệp vụ, kiểm thử xuyên suốt và báo cáo cuối kỳ.

## Công nghệ dự kiến

ASP.NET Core / C# / .NET 10; PostgreSQL; RabbitMQ; SignalR. Giao diện ngày 1 dùng HTML/CSS/JavaScript được API phục vụ trực tiếp, chưa cần Node.js. EF Core và các client RabbitMQ/SignalR sẽ được thêm ở mốc triển khai tương ứng. .NET 10 đã có trên máy phát triển; [chính sách hỗ trợ Microsoft](https://dotnet.microsoft.com/en-us/platform/support/policy) và [tài liệu SignalR](https://learn.microsoft.com/en-us/aspnet/core/signalr/hubs?view=aspnetcore-10.0).

## Chạy bộ khung

Cần .NET SDK 10.0.x. Chạy các lệnh ở thư mục chứa README này.

```sh
dotnet restore CustomerSupport.slnx
dotnet build CustomerSupport.slnx --no-restore
dotnet run --no-build --project src/Support.Api --urls http://localhost:5080
```

Mở <http://localhost:5080>. Ở hai terminal khác:

```sh
dotnet run --no-build --project src/Support.AssignmentWorker --urls http://localhost:5081
```

```sh
dotnet run --no-build --project src/Support.Notifications --urls http://localhost:5082
```

Các đường dẫn:

| Thành phần | Endpoint |
| --- | --- |
| Trang khởi đầu | `http://localhost:5080/` |
| Thông tin dự án | `http://localhost:5080/api/project` |
| API liveness | `http://localhost:5080/health` |
| Worker liveness | `http://localhost:5081/health` |
| Notifications liveness | `http://localhost:5082/health` |
| SignalR Hub | `http://localhost:5082/hubs/tickets` |

`/health` chỉ xác nhận tiến trình đang chạy, **không** xác nhận database/queue hay luồng nghiệp vụ sẵn sàng. Hub chưa gửi dữ liệu nghiệp vụ và chưa có xác thực; chỉ chạy cục bộ trong giai đoạn này.

## Chuẩn bị hạ tầng cho mốc tiếp theo

Cần Docker Engine/Docker Desktop đang chạy và Docker Compose v2.

```sh
cp .env.example .env
# Sửa hai mật khẩu trong .env trước khi chạy.
docker compose up -d --wait
docker compose ps
```

PostgreSQL ở `localhost:5432`; RabbitMQ AMQP ở `localhost:5672`; giao diện RabbitMQ ở <http://localhost:15672>. Thông tin đăng nhập lấy từ `.env`. Cấu hình chỉ mở cổng trên localhost. `.env` được Git bỏ qua. Dừng hạ tầng bằng `docker compose down` (giữ volume dữ liệu).

## Kiểm tra

```sh
dotnet build CustomerSupport.slnx
python3 scripts/smoke.py
```

Script tự mở ba tiến trình trên các cổng ngẫu nhiên, kiểm tra HTTP và SignalR negotiate, rồi dừng tiến trình. Cần Python 3.10+. Kiểm tra này không thay thế kiểm thử ticket/database/RabbitMQ khi các phần đó được triển khai. File `docs/ci.workflow.example.yml` chứa cấu hình build và smoke cho mỗi push/PR, nhưng chưa được kích hoạt: phiên đăng nhập GitHub hiện tại thiếu quyền `workflow`. Xem `docs/github.md` để bật sau.

## Cấu trúc

```text
src/
  Support.Api/                # HTTP API và trang khởi đầu
  Support.AssignmentWorker/   # Tiến trình xử lý nền; consumer chưa triển khai
  Support.Notifications/     # SignalR Hub; consumer sự kiện chưa triển khai
  Support.Domain/            # Enum nghiệp vụ ban đầu
  Support.Contracts/         # Bản nháp hợp đồng sự kiện v1
docs/                        # Yêu cầu, kiến trúc, kế hoạch, kiểm chứng
scripts/smoke.py              # Kiểm tra bộ khung có chạy được
compose.yaml                 # PostgreSQL và RabbitMQ cục bộ
```

## Đọc tiếp

- [Phạm vi và tiêu chí nghiệm thu](docs/requirements.md)
- [Kiến trúc và mô hình dữ liệu](docs/architecture.md)
- [Hợp đồng API dự kiến](docs/api.md)
- [Kế hoạch 21 ngày](docs/plan.md)
- [Kết quả kiểm tra ngày 1](docs/verification.md)
- [Hướng dẫn GitHub](docs/github.md)

Ngày tiếp theo: triển khai database/migrations và tạo, xem danh sách, xem chi tiết yêu cầu. Không bật giao diện xử lý nghiệp vụ trước khi có dữ liệu thật và kiểm tra quyền.
