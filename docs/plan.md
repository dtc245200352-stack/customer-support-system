# Kế hoạch 21 ngày

**Cập nhật 30/11/2026:** đã hoàn thành gộp phạm vi ngày 2–5 theo yêu cầu. Bảng dưới là lịch dự kiến ban đầu; xem [tiến độ thực tế](progress.md). Mốc tiếp theo là ngày 6.

Mốc bắt đầu thực hiện: 29/11/2026, múi giờ Việt Nam. Ngày 21: 19/12/2026. Đây là lịch nội bộ, cần điều chỉnh theo hạn nộp chính thức và thời gian thực tế.

| Ngày | Ngày tháng | Công việc | Điều kiện hoàn tất |
| --- | --- | --- | --- |
| 1 | 29/11 | Khởi tạo solution, tài liệu, cấu hình hạ tầng, GitHub | Build/smoke pass; commit đầu tiên; ghi rõ hạn chế |
| 2 | 30/11 | Chốt ERD, API và xác thực; tạo database/migrations | Database tạo lại từ đầu được |
| 3 | 01/12 | Tạo ticket và validation | Dữ liệu lưu thật; lỗi đầu vào có test |
| 4 | 02/12 | Danh sách, chi tiết, lọc/phân trang | Không đọc được ticket ngoài quyền |
| 5 | 03/12 | Vai trò, tài khoản và dữ liệu mẫu | Đăng nhập và phân quyền cơ bản hoạt động |
| 6 | 04/12 | RabbitMQ, outbox publisher | Yêu cầu đã nhận không mất khi broker tạm dừng |
| 7 | 05/12 | Worker gán nhóm, lịch sử | New tự chuyển Assigned qua queue thật |
| 8 | 06/12 | Chuyển trạng thái, concurrency | Đúng quyền, đúng thứ tự, không ghi đè âm thầm |
| 9 | 07/12 | Notification consumer + SignalR | API và Worker đều phát được sự kiện |
| 10 | 08/12 | Nhận thông báo đúng người, reconnect | Hai tài khoản nhận đúng sự kiện |
| 11 | 09/12 | Giao diện khách hàng | Tạo/xem ticket bằng UI |
| 12 | 10/12 | Giao diện nhân viên | Xử lý yêu cầu được giao |
| 13 | 11/12 | Lịch sử, lọc, báo lỗi và trạng thái tải | UI dùng được với dữ liệu rỗng/lỗi |
| 14 | 12/12 | Demo xuyên suốt lần 1 | Tạo → gán → xử lý → giải quyết trên UI |
| 15 | 13/12 | Retry, DLQ, duplicate handling | Không tạo tác dụng phụ trùng khi redelivery |
| 16 | 14/12 | Kiểm thử phân quyền và dữ liệu | Có ca kiểm thử thành công và thất bại |
| 17 | 15/12 | Sửa lỗi, kiểm tra khởi động lại | Build sạch; dữ liệu còn; demo lặp lại được |
| 18 | 16/12 | README cuối, sơ đồ, đóng gói | Chạy được trên môi trường sạch |
| 19 | 17/12 | Báo cáo và slide | Mô tả đúng code, có bằng chứng kiểm thử |
| 20 | 18/12 | Tập bảo vệ, demo lỗi hạ tầng | Giải thích được RabbitMQ, Worker, SignalR |
| 21 | 19/12 | Dự phòng, kiểm tra bài nộp | Chốt bản nộp, tài liệu và dữ liệu mẫu |

## Quy tắc theo dõi

- Mỗi mốc có issue với checklist và điều kiện nghiệm thu.
- Commit theo thay đổi có nghĩa; không tạo lịch sử commit giả.
- Cuối mỗi ngày ghi: đã xong, bằng chứng kiểm tra, còn lỗi, việc tiếp theo.
- Từ ngày 15, ưu tiên sửa lỗi và tài liệu; tính năng thêm chỉ làm khi R01–R08 đạt.
- Nếu thiếu thời gian, bỏ dashboard/file/email; giữ queue, Worker, realtime và lịch sử.
