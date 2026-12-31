# Kịch bản trình diễn Demo (1 Cửa thông minh, không cần ESP32-S3) – VDK

1. Chạy `CHAY_WEB.cmd` hoặc lệnh:
   ```powershell
   dotnet run --project SmartDoor.Web/SmartDoor.Web.csproj --launch-profile Demo
   ```
2. Mở **http://127.0.0.1:5081** và đăng nhập tài khoản **Admin**. (Lưu ý: cổng `5080` là `SmartDoorPing` cũ, không phải website VDK.)
3. Vào **Mô phỏng thiết bị** (`/Simulator`):
   - Kiểm tra trạng thái thẻ trước khi quét trong danh sách thả xuống.
   - Quét thẻ hợp lệ (`A1B2C301`) → LCD hiện `XAC THUC OK / MO KHOA`, **LED xanh** sáng, **Servo SG90** mở khóa (mô phỏng).
   - Quét thẻ chưa đăng ký (`FFFFFFFF`) hoặc thẻ đang bị khóa → **LED đỏ** sáng, **Buzzer** cảnh báo.
   - Bấm **Mở cửa** / **Đóng cửa** mô phỏng **Reed Switch**.
   - Kéo thanh trượt **DHT11** & **HC-SR04** → bấm **Gửi dữ liệu cảm biến**.
4. Vào **Tổng quan** (`/Dashboard`) xem thống kê, biểu đồ và trạng thái cửa cập nhật từ database.
5. Vào **Phân quyền ra vào** → thu hồi quyền của người dùng vừa quét → quay lại quét để chứng minh hệ thống từ chối ngay lập tức và **vẫn tiếp tục từ chối sau khi khởi động lại ứng dụng**.
