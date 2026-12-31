# Hướng dẫn tích hợp phần cứng – VDK

Danh sách 10 nhóm linh kiện thực tế của nhóm VDK:
1. **MKE-K01 ESP32-S3 N4** (Flash 4MB, không PSRAM, Arduino IDE): Kết nối Wi-Fi, gọi Web API với header `X-Device-Key`.
2. **RFID RC522**: Đọc UID thẻ và gửi tới `POST /api/access/request`.
3. **Keypad 4x4**: Nhập mã PIN (gửi qua kết nối bảo mật khi triển khai thật).
4. **LCD 16x2**: Hiển thị 2 dòng × 16 ký tự từ phản hồi server.
5. **LED xanh & LED đỏ**: Báo xác thực thành công / thất bại.
6. **Buzzer**: Phát âm báo / cảnh báo khi sai quá số lần quy định.
7. **HC-SR04**: Đo khoảng cách (cm) phát hiện vật thể đến gần cửa (không dùng để mở khóa).
8. **DHT11**: Đo nhiệt độ (°C) và độ ẩm (%), gửi qua `POST /api/iot/sensor-data`.
9. **Reed Switch**: Xác định cửa đang đóng hoặc mở, gửi qua `POST /api/iot/door/status`.
10. **Servo SG90**: Thực hiện lệnh khóa / mở khóa theo quyết định từ server.

> Không tự giả định chân GPIO hoặc sơ đồ đấu dây khi chưa đối chiếu datasheet của bo mạch và từng module.

