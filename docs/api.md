# API dự kiến — chưa triển khai ngày 1

Prefix giữ nguyên theo đề. Định danh UUID; thời gian ISO 8601 UTC. JSON enum dùng chuỗi. Endpoint thật hiện có chỉ là `/health`, `/api/project` và Hub kết nối.

| Method | Path | Quyền dự kiến | Kết quả |
| --- | --- | --- | --- |
| POST | /tickets | Khách hàng đăng nhập | 201 + Location + ticket New |
| GET | /tickets | Phạm vi theo vai trò | 200 + items, page, pageSize, total |
| GET | /tickets/{id} | Người gửi/nhân viên được phép/admin | 200 hoặc 404 |
| PATCH | /tickets/{id}/status | Nhân viên được phép/admin | 200 + ticket mới; 409 nếu xung đột |
| GET | /users/{userId}/tickets | Chính người dùng đó/admin | 200 danh sách phân trang |

## Tạo yêu cầu

```json
{
  "title": "Không đăng nhập được",
  "description": "Hệ thống báo lỗi khi đăng nhập bằng email của tôi.",
  "category": "Technical",
  "priority": "Normal"
}
```

RequesterId lấy từ danh tính đã xác thực, không tin giá trị client gửi. Title 5–200 ký tự; description 10–5000 ký tự; trim trước khi validate. Category/Priority phải thuộc tập hỗ trợ. Các giới hạn là đề xuất, cần áp dụng thống nhất ở UI và API.

## Cập nhật trạng thái

```json
{ "status": "InProgress", "version": 2 }
```

Version sai hoặc chuyển trạng thái không hợp lệ trả 409. Request hợp lệ cập nhật version, lịch sử và outbox trong cùng transaction.

## Danh sách và lỗi

Query dự kiến: `page=1&pageSize=20&status=Assigned&priority=High&search=...`; pageSize tối đa 100. Áp dụng phạm vi quyền trước lọc/đếm/phân trang để không rò rỉ dữ liệu. 400 dữ liệu sai; 401 chưa đăng nhập; 403 không có quyền thao tác; 404 không tìm thấy/không được xem đối tượng; 409 xung đột. Lỗi theo Problem Details, có mã lỗi và traceId, không trả stack trace.

## Bổ sung sau 5 API bắt buộc

`GET /tickets/{id}/history`, API xác thực và phân công thủ công sẽ được mô tả khi triển khai. Hub `/hubs/tickets` dự kiến phát `TicketChanged` có EventId, TicketId, Status, Version; chưa có sự kiện nghiệp vụ ở ngày 1.
