# GitHub và cách tiếp tục

Repository được khởi tạo riêng trong thư mục này. Chỉ chạy lệnh Git sau khi chuyển vào thư mục có README và CustomerSupport.slnx; không chạy `git add .` từ thư mục cha.

```sh
git status
git log --oneline -5
git remote -v
```

Nhánh khởi đầu: `codex/day-01-foundation`. GitHub sẽ sử dụng nhánh đã push đầu tiên làm nhánh mặc định nếu chưa cấu hình khác. Có thể chuẩn hóa main khi bắt đầu quy trình PR.

## Cập nhật sau mỗi mốc

```sh
dotnet build CustomerSupport.slnx
python3 scripts/smoke.py
git status
git diff
git add <cac-file-da-kiem-tra>
git commit -m "feat: add ticket creation and persistence"
git push
```

Thay phần `<cac-file-da-kiem-tra>` bằng tên file thực tế. Không commit `.env`, mật khẩu, token, thư mục build hoặc dữ liệu cá nhân. `.env.example` chỉ chứa placeholder.

## Nếu xác thực hết hạn

```sh
gh auth login --hostname github.com --web
gh auth status
```

Đăng nhập bằng trình duyệt trên máy của bạn; không gửi token/mật khẩu vào chat. Việc đẩy code chỉ được ghi nhận hoàn tất khi remote và commit trên GitHub đã kiểm tra thành công.

## Bật CI sau khi có quyền workflow

GitHub đã từ chối push file trong `.github/workflows` vì phiên OAuth hiện tại thiếu scope `workflow`. Bộ khung được lưu cùng file mẫu chưa hoạt động tại `docs/ci.workflow.example.yml`; kiểm tra local vẫn chạy bằng script smoke.

Khi chủ tài khoản đã cấp quyền phù hợp hoặc thao tác bằng giao diện GitHub, đưa nội dung file mẫu vào `.github/workflows/ci.yml`. GitHub Actions sẽ build và chạy smoke cho các lần push/PR. Không coi CI đã pass cho đến khi xem được kết quả run trong tab Actions.
