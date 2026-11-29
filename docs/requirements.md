# Phạm vi và tiêu chí nghiệm thu

Nguồn yêu cầu: ảnh đề tài 07 do người dùng cung cấp. Các phần “đề xuất” bên dưới là quyết định thiết kế ban đầu, có thể điều chỉnh khi nhận rubric hoặc yêu cầu công nghệ từ giảng viên.

## Bắt buộc theo đề

| Mã | Yêu cầu | Cách nghiệm thu cuối dự án |
| --- | --- | --- |
| R01 | Tạo yêu cầu hỗ trợ | Yêu cầu hợp lệ được lưu và có mã tra cứu; dữ liệu sai trả lỗi rõ ràng. |
| R02 | Danh sách và chi tiết | Tìm thấy yêu cầu đã tạo, xem đủ trường nghiệp vụ. |
| R03 | Đưa yêu cầu mới vào queue | Quan sát được message thật ở RabbitMQ khi Worker tạm dừng. |
| R04 | Worker phân công theo quy tắc | Khởi động Worker và thấy yêu cầu được gán nhóm, trạng thái Assigned. |
| R05 | Cập nhật trạng thái | Chạy được New → Assigned → InProgress → Resolved. |
| R06 | Phát sự kiện khi đổi trạng thái/người xử lý | API và Worker đều tạo sự kiện sau thay đổi được lưu. |
| R07 | Thông báo realtime cho client liên quan | Hai trình duyệt thấy cập nhật đúng người mà không tải lại trang. |
| R08 | Lưu lịch sử | Mỗi thay đổi có trạng thái trước/sau, tác nhân và thời điểm. |

Dữ liệu tối thiểu: người gửi, nội dung, mức ưu tiên, nhóm hoặc người xử lý, trạng thái. Giữ đúng 5 endpoint đề bài; mô tả ở `api.md`.

## Đề xuất trong phạm vi 3 tuần

- Khách hàng: tạo và xem yêu cầu của mình.
- Nhân viên: xem yêu cầu của nhóm mình, nhận xử lý và chuyển trạng thái.
- Quản trị viên: xem toàn bộ và điều chỉnh phân công.
- Bổ sung tiêu đề, danh mục, mã hiển thị, ngày tạo/cập nhật và phiên bản chống ghi đè.
- Lọc, phân trang, báo lỗi đầu vào, lịch sử theo dòng thời gian.
- Quy tắc gán nhóm: Technical → Kỹ thuật; Billing → Thanh toán; General → Chăm sóc khách hàng. Worker chỉ cần gán nhóm để đáp ứng đề; nhận/gán nhân viên là bước tiếp theo.
- Chuyển trạng thái: Worker gán New → Assigned; nhân viên hợp lệ chuyển Assigned → InProgress → Resolved. Chuyển khác trả 409. Chưa hỗ trợ mở lại, hủy hoặc đóng tự động.
- Lưu UTC; hiển thị theo múi giờ người dùng. Không dùng thời gian client làm thời gian lịch sử.

## Chất lượng phải kiểm chứng trước khi nộp

1. Người dùng không xem/sửa hoặc đăng ký nhận sự kiện của yêu cầu ngoài quyền.
2. Broker gián đoạn không làm mất sự kiện của yêu cầu đã tiếp nhận.
3. Consumer nhận lại cùng message không ghi lịch sử/phân công trùng.
4. Lỗi tạm thời được retry có giới hạn; message lỗi đi dead-letter queue.
5. Client kết nối lại lấy trạng thái mới từ API; sự kiện cũ không ghi đè trạng thái mới.
6. Dữ liệu còn sau khi khởi động lại ứng dụng; hướng dẫn chạy từ checkout sạch sử dụng được.

## Ngoài phạm vi ban đầu

AI/chatbot, thanh toán, email/SMS, file đính kèm, SLA tự động, Kubernetes, phân công học máy. Chỉ thêm sau khi R01–R08 được kiểm chứng và còn đủ thời gian.

## Các giả định cần xác nhận khi có thông tin

Tạm lập kế hoạch cho một người, 3–5 giờ/ngày; chưa có yêu cầu công nghệ bắt buộc. Chưa có mẫu báo cáo, rubric, hạn nộp chính xác hoặc yêu cầu triển khai online. Ngày 21 trong kế hoạch là mốc nội bộ, không phải hạn do giảng viên xác nhận.
