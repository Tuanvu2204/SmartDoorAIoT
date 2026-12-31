# Ca kiểm thử & tiến độ xác minh

| Mã | Nội dung | Kết quả mong đợi | Trạng thái |
|---|---|---|---|
| TC-01 | Tạo Admin lần đầu trên localhost | Tạo xong, khóa `/Account/Setup` | Đã triển khai |
| TC-02 | Quét `A1B2C301` tại Cửa chính (lịch sử trống) | `Allowed`, lưu 1 log | Đã triển khai |
| TC-03 | Thu hồi quyền Minh Anh, quét lại `A1B2C301` | `Denied` (quyền đã thu hồi), tổng 2 log | Đã triển khai |
| TC-04 | Gửi lại `requestId` trùng | Trả quyết định cũ, không ghi thêm log | Đã triển khai |
| TC-05 | Quét thẻ lạ `FFFFFFFF` | `Denied`, `UserId = null` | Đã triển khai |
| TC-06 | Quét thẻ bị khóa `A1B2C308` | `Denied` (thẻ đang bị khóa) | Đã triển khai |
| TC-07 | API thiết bị thiếu `X-Device-Key` | HTTP `401 Unauthorized` | Đã triển khai |
| TC-08 | `POST /api/ai/recognize` | HTTP `501 Not Implemented` | Đã triển khai |
| TC-09 | Xuất CSV UTF-8 | Có BOM UTF-8, chặn CSV injection | Đã triển khai |

