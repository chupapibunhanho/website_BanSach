# Cấu hình gửi mã đăng ký

Đặt các biến môi trường cho tiến trình chạy Visual Studio/IIS Express theo tên trong `smtp.example.env`; đây là file ví dụ, không chứa thông tin thật và ứng dụng không tự đọc file này. Với Gmail, dùng SMTP host `smtp.gmail.com`, port `587`, tài khoản Gmail và App Password được cấp cho tài khoản. Đặt địa chỉ gửi phù hợp với tài khoản SMTP. Bắt buộc TLS; không tắt xác minh chứng chỉ. Không ghi mật khẩu thật vào source hoặc file mẫu.

Khởi động lại Visual Studio/IIS Express sau khi đặt biến môi trường. Đăng ký sẽ không tạo tài khoản nếu gửi email thất bại. Phiên OTP và giới hạn tần suất nằm trong bộ nhớ tiến trình; khởi động lại IIS sẽ yêu cầu đăng ký lại và nhiều máy chủ không chia sẻ trạng thái. Cần HTTPS khi triển khai thực tế.

Database hiện không có cột lưu xác minh email hoặc số điện thoại ở cấp tài khoản. Xác minh xảy ra trước khi tạo tài khoản; không có lịch sử xác minh lâu dài. Nội dung điều khoản và chính sách vẫn cần được cung cấp thật.