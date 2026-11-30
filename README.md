# Hệ thống hỗ trợ yêu cầu khách hàng

Đề tài 07: tiếp nhận yêu cầu, phân công qua RabbitMQ và Worker, cập nhật trạng thái bằng SignalR, lưu lịch sử thay đổi.

**Đã hoàn thành phạm vi ngày 1–5 vào 30/11/2026.** Có database thật, tài khoản, phân quyền, tạo/tra cứu yêu cầu và giao diện cơ bản. RabbitMQ, phân công tự động, cập nhật trạng thái và thông báo nghiệp vụ thuộc các mốc tiếp theo; chưa phải toàn bộ đề tài đã hoàn thành.

## Chức năng hiện có

- ASP.NET Core Identity: đăng ký Customer, đăng nhập, đăng xuất, xem tài khoản; mật khẩu hash, cookie HttpOnly, CSRF, lockout và giới hạn đăng nhập.
- PostgreSQL + EF Core migration: tài khoản/vai trò, nhóm, thành viên nhóm, ticket, lịch sử, outbox và bảng dành cho chống message trùng.
- `POST /tickets`, `GET /tickets`, `GET /tickets/{id}`, `GET /users/{userId}/tickets`, `GET /tickets/{id}/history`.
- Tạo ticket New + lịch sử + sự kiện outbox trong một transaction. Outbox **chưa được gửi sang RabbitMQ**.
- Lọc trạng thái/ưu tiên/danh mục, tìm tiêu đề/mã, phân trang và sắp xếp ổn định.
- Customer chỉ xem ticket của mình; Agent xem ticket thuộc nhóm hoặc được giao trực tiếp; Admin xem tất cả.
- Giao diện `/desk.html`: đăng ký/đăng nhập, tạo, danh sách, lọc, chi tiết, lịch sử và đăng xuất. Dữ liệu người dùng được hiển thị bằng text, không chèn HTML.
- Seed phát triển: 5 tài khoản, 3 nhóm, 4 ticket mẫu; chạy lại không nhân bản hoặc đổi mật khẩu.
- Worker và Notification Service vẫn ở mức scaffold; SignalR chỉ kiểm tra kết nối.

## Công nghệ

.NET 10 / C#, ASP.NET Core, Identity, EF Core 10, Npgsql 10, PostgreSQL; RabbitMQ và SignalR cho giai đoạn sau. Giao diện dùng HTML/CSS/JavaScript cùng origin với API, không cần Node.js để chạy.

Đã kiểm thử trên .NET SDK 10.0.403 và PostgreSQL 16.15 có sẵn trên máy. Compose chuẩn bị PostgreSQL 17; container chưa được chạy trong đợt này vì Docker daemon chưa hoạt động.

## Chạy từ checkout mới

Cần .NET SDK 10.0.x, Python 3.10+, PostgreSQL đang chạy (hoặc Docker Compose v2).

```sh
dotnet restore CustomerSupport.slnx
dotnet build CustomerSupport.slnx --no-restore
python3 scripts/configure.py
# Nếu dùng Docker:
docker compose up -d postgres --wait
python3 scripts/run.py seed
python3 scripts/run.py api
```

Mở <http://localhost:5080/desk.html>. Tự đăng ký tài khoản khách hàng hoặc dùng tài khoản mẫu bên dưới.

`configure.py` sinh mật khẩu ngẫu nhiên vào `.env` và không ghi đè file đã có. `.env` được Git bỏ qua. Nếu dùng PostgreSQL có sẵn, chỉnh `POSTGRES_HOST`, `POSTGRES_PORT`, `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` theo database riêng của đề tài. Không khởi động Compose trên cổng đang được PostgreSQL khác sử dụng.

`run.py` đọc `.env` dưới dạng dữ liệu, không chạy shell từ file này. Biến môi trường có ưu tiên cao hơn `.env`. Không tự migration khi API khởi động; chạy `python3 scripts/run.py migrate` khi cập nhật schema. `seed` bao gồm migrate và chỉ cho phép trong môi trường Development. Không cần bật RabbitMQ để thử phạm vi ngày 5.

| Email mẫu | Vai trò | Phạm vi |
| --- | --- | --- |
| alice@example.test | Customer | Yêu cầu của An |
| bob@example.test | Customer | Yêu cầu của Bình |
| tech@example.test | Agent | Nhóm Kỹ thuật |
| billing@example.test | Agent | Nhóm Thanh toán |
| admin@example.test | Admin | Tất cả yêu cầu |

Mật khẩu mẫu là giá trị **`Seed__Password` trong `.env` trên máy bạn**. Không có mật khẩu thật trong repository. Chạy seed lại giữ nguyên mật khẩu của các tài khoản đã tạo. Ticket có nhãn `[Mẫu]` và lịch sử `DemoSnapshot` là dữ liệu seed kiểm tra quyền, không phải kết quả Worker.

Cookie chỉ dùng HTTP cục bộ khi Development. Khi chuyển sang Production cần HTTPS, cấu hình key persistence/protection và quy trình cấp tài khoản thật; không bật seed mẫu.

## Endpoint hiện có

| Endpoint | Ý nghĩa |
| --- | --- |
| `/` | Trang giới thiệu tiến độ |
| `/desk.html` | Không gian hỗ trợ cơ bản |
| `/health` | Tiến trình API đang sống; không đại diện queue/database |
| `/health/ready` | PostgreSQL kết nối được và migration đã áp dụng |
| `/auth/csrf` | CSRF request token dùng cùng cookie |
| `/auth/register`, `/auth/login`, `/auth/logout`, `/auth/me` | Tài khoản |
| `/tickets`, `/tickets/{id}`, `/tickets/{id}/history` | Tạo/tra cứu/lịch sử theo quyền |
| `/users/{userId}/tickets` | Danh sách của bản thân hoặc Admin |

Hợp đồng request/response, mã lỗi và quyền: [docs/api.md](docs/api.md). `PATCH /tickets/{id}/status` chưa triển khai, dự kiến ngày 8.

Chạy Worker/Notification scaffold khi cần kiểm tra riêng:

```sh
dotnet run --no-build --project src/Support.AssignmentWorker --urls http://localhost:5081
dotnet run --no-build --project src/Support.Notifications --urls http://localhost:5082
```

## Kiểm thử

```sh
python3 scripts/smoke.py
# Tạo database riêng tên support_integration_tests trước; owner là POSTGRES_USER.
# Cần psql trong PATH, hoặc đặt PSQL=/duong/dan/toi/psql.
python3 scripts/integration.py
```

Integration tự migrate/seed database test, mở API trên cổng tạm, kiểm tra qua HTTP thật và dừng API khi xong. Chỉ chạy khi tên database kết thúc `_tests` và khác database ứng dụng. Script giữ dữ liệu test để tra cứu, không drop database. `TEST_DATABASE_NAME` cho phép dùng database test riêng khác.

**51 kiểm tra tích hợp đã đạt**: phân quyền giữa khách hàng/nhóm, đầu vào không hợp lệ, CSRF, lockout, giới hạn đăng nhập, mật khẩu hash, lọc/phân trang, transaction rollback khi outbox lỗi, dữ liệu và phiên còn sau khi API khởi động lại. Xem [báo cáo ngày 2–5](docs/verification-day5.md).

CI ở `docs/ci.workflow.example.yml` vẫn là **file mẫu chưa kích hoạt** do phiên GitHub hiện tại thiếu quyền `workflow`. Không coi kiểm thử local là CI đã pass. [Cách bật CI](docs/github.md).

## Cấu trúc

```text
src/
  Support.Api/                # Auth, ticket endpoints, seed CLI, giao diện
  Support.Infrastructure/     # Identity, DbContext, migrations
  Support.Domain/             # Entity và enum nghiệp vụ
  Support.Contracts/          # Sự kiện v1
  Support.AssignmentWorker/   # Scaffold, consumer chưa triển khai
  Support.Notifications/      # Hub scaffold, chưa gửi dữ liệu ticket
scripts/                     # Cấu hình, chạy, smoke và integration
compose.yaml                 # Hạ tầng PostgreSQL/RabbitMQ cục bộ
```

- [Phạm vi và tiêu chí](docs/requirements.md)
- [Kiến trúc](docs/architecture.md) · [ERD và quyết định ngày 5](docs/database.md)
- [Kế hoạch 21 ngày](docs/plan.md) · [Tiến độ thực tế](docs/progress.md)
- [Kiểm tra lịch sử ngày 1](docs/verification.md) · [Kiểm tra ngày 2–5](docs/verification-day5.md)

**Mốc tiếp theo: ngày 6 — publisher đọc outbox và gửi message thật qua RabbitMQ.**
