# Thẩm định phần dùng AI

## 1. Đã nhờ AI việc gì

| # | Việc nhờ AI | Prompt (rút gọn) |
|---|---|---|
| 1 | Sinh ca kiểm thử cho SauceDemo (Lab 7) | (dán prompt thật của bạn ở Lab 7) |
| 2 | Hướng dẫn quy trình Git, CI, README, profile cho Lab 8 | "Chỉ tôi làm phần C, D, E của Lab 8" |
| 3 | Viết code framework (POM, BaseTest, data-driven, 19 ca test) và workflow `tests.yml` | "Tạo source code cho tôi" / "Làm cho tôi A, B luôn" |
| 4 | Soạn khung README và AI_REVIEW | "Tạo file README và AI_REVIEW cho tôi" |

## 2. Bảng chọn lọc ca test (giữ / bỏ)

Giữ 19 ca, chia 4 nhóm:

| Nhóm | Ca giữ | Lý do giữ |
|---|---|---|
| Đăng nhập (7) | 6 ca từ users.json + đăng xuất | Luồng chính + các ca lỗi, dữ liệu tách file JSON |
| Trang sản phẩm (4) | Số lượng SP, sắp xếp giá tăng/giảm, tên Z→A | Kiểm tra kết quả rõ ràng, không phụ thuộc dữ liệu ngẫu nhiên |
| Giỏ hàng (3) | Biểu tượng giỏ, nội dung giỏ, xóa sản phẩm | Luồng nghiệp vụ cốt lõi |
| Thanh toán (5) | 4 ca từ checkout_cases.json + tổng tiền | Có ca hợp lệ, ca thiếu trường và kiểm tra tính toán |

| Ca AI gợi ý | Giữ / Bỏ | Lý do |
|---|---|---|
| (điền ca bạn đã BỎ ở Lab 7, ví dụ ca phụ thuộc ảnh/hiệu ứng) | Bỏ | (lý do thật) |

## 3. AI sai chỗ nào (đã bắt được)

| Sai sót của AI | Cách phát hiện | Cách sửa |
|---|---|---|
| Hiểu nhầm file zip tham khảo là repo của tôi, hướng dẫn theo sai tài khoản (daolta4 thay vì Hoangminhv31) | Đối chiếu với link repo thật | Dùng đúng link repo của mình |
| Comment trong BasePage.cs có chữ Thread.Sleep, vi phạm tiêu chí | Chạy Select-String tìm Thread.Sleep | Viết lại comment |
| README có link mẫu và chú thích SỬA chưa thay | Đọc lại README | Thay bằng thông tin thật |
| Workflow chỉ chạy PR vào main nhưng nhánh mặc định là master | Thấy PR ghi "into master" | Đổi tên nhánh master thành main |

## 4. Ba điểm luôn kiểm tra khi nhờ AI viết README

1. Có bịa tính năng không? (đối chiếu với code thật)
2. Lệnh có chạy đúng không? (tự chạy trên thư mục trống)
3. Giọng văn có phóng đại không?
