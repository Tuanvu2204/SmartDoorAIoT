# Kịch bản trình diễn Demo (không cần ESP32-S3) – VDK

1. Chạy `CHAY_WEB.cmd` hoặc nhấn **F5** trong Visual Studio với profile **Demo**.
2. Mở **http://127.0.0.1:5081** và đăng nhập tài khoản **Admin**.
3. Vào **Mô phỏng thiết bị** (`/Simulator`):
   - Quét thẻ `A1B2C301` → LCD hiện `XAC THUC OK / MO KHOA`, **LED xanh** sáng, **Servo SG90** mở khóa (mô phỏng).
   - Quét thẻ `A1B2C308` (bị khóa) hoặc `FFFFFFFF` (chưa đăng ký) → **LED đỏ** sáng, **Buzzer** cảnh báo.
   - Bấm **Mở cửa** / **Đóng cửa** mô phỏng **Reed Switch**.
   - Kéo thanh trượt **DHT11** & **HC-SR04** → bấm **Gửi dữ liệu cảm biến**.
4. Vào **Tổng quan** (`/Dashboard`) xem thống kê, biểu đồ và trạng thái cửa cập nhật từ database.
5. Vào **Phân quyền ra vào** → thu hồi quyền của **Chí Bảo** → quay lại quét `A1B2C301` để chứng minh hệ thống từ chối ngay lập tức.

