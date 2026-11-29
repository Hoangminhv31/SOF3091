# Lab 7 — Phần A: Prompt & sinh bộ test case

## 1. Tính năng chọn

**Thêm sản phẩm vào giỏ hàng và thanh toán** trên https://www.saucedemo.com
(luồng: Inventory → Cart → Checkout Step One → Overview → Complete).

Lý do chọn: bám đúng ví dụ của đề, và repo Bài 5 đã có sẵn `LoginPage`, `InventoryPage`, `CheckoutPage`, `BasePage.Tim()`, nên Phần C có thể sinh thêm một `CartPage` mới mà vẫn tái dùng được các Page Object cũ.

---

## 2. Prompt (nguyên văn)

Prompt gồm đủ 4 thành phần: **Vai trò · Ngữ cảnh framework · Yêu cầu rõ · Định dạng đầu ra**.

````text
# 1. VAI TRÒ
Bạn là một QA Automation Engineer có 5 năm kinh nghiệm kiểm thử web bằng
Selenium C# + NUnit, đang thiết kế bộ test case cho một trang thương mại điện tử.

# 2. NGỮ CẢNH FRAMEWORK
- Trang cần kiểm thử: https://www.saucedemo.com (trang demo bán hàng).
- Framework hiện có (.NET 10, NUnit 4.3.2, Selenium 4.46):
  + Core/BaseTest.cs: tạo driver, mở BaseUrl trước mỗi test, chụp ảnh khi rớt.
  + Pages/BasePage.cs: có hàm Tim(By) tìm phần tử KÈM chờ (WebDriverWait).
  + Pages/LoginPage.cs, InventoryPage.cs, CheckoutPage.cs đã có (Page Object Model,
    locator private).
  + Tests/DataDrivenCheckoutTests.cs đã có: test form thanh toán đọc từ JSON.
- Đăng nhập bằng tài khoản standard_user / secret_sauce.
- Test case sẽ được tự động hóa bằng framework trên, nên mỗi ca phải kiểm tra
  được bằng Selenium (có phần tử/văn bản quan sát được trên giao diện).

# 3. YÊU CẦU
Tính năng: THÊM SẢN PHẨM VÀO GIỎ HÀNG VÀ THANH TOÁN (từ trang danh sách sản
phẩm tới màn hình "Thank you for your order!").

Hãy liệt kê bộ test case đầy đủ gồm 3 nhóm:
- CA THƯỜNG (happy path): luồng đúng, dữ liệu hợp lệ.
- CA BIÊN (boundary/edge): giá trị biên, số lượng biên, dữ liệu đặc biệt.
- CA LỖI (negative): dữ liệu sai/thiếu, thao tác sai thứ tự.
Mỗi nhóm tối thiểu 5 ca. Không đưa ca về đăng nhập (đã có bộ test riêng).
Chỉ nêu ca bạn tin là áp dụng được cho một trang bán hàng như vậy, không bịa
chức năng mà bạn không chắc có.

# 4. ĐỊNH DẠNG ĐẦU RA
Trình bày DẠNG BẢNG Markdown, các cột đúng thứ tự:
| ID | Nhóm | Tên ca test | Tiền điều kiện | Các bước | Kết quả mong đợi | Mức ưu tiên (Cao/TB/Thấp) |
- ID dạng TC01, TC02...
- Tên ca viết tiếng Việt, ngắn gọn, theo kiểu: Tinh_nang_DieuKien_KetQua.
- Các bước đánh số 1, 2, 3 trong cùng một ô, ngăn cách bằng <br>.
- Kết thúc bằng 2–3 câu nêu ca nào bạn kém chắc chắn nhất cần người kiểm lại.
````

---

## 3. Danh sách AI trả về

> Bản nháp chưa thẩm định. Việc đối chiếu với trang thật là **Phần B**.

### Nhóm 1 — Ca thường

| ID | Nhóm | Tên ca test | Tiền điều kiện | Các bước | Kết quả mong đợi | Ưu tiên |
|---|---|---|---|---|---|---|
| TC01 | Thường | GioHang_ThemMotSanPham_BadgeBang1 | Đã đăng nhập, ở trang Inventory | 1. Bấm "Add to cart" ở Sauce Labs Backpack | Nút đổi thành "Remove"; biểu tượng giỏ hiện badge "1" | Cao |
| TC02 | Thường | GioHang_ThemNhieuSanPham_BadgeDemDung | Đã đăng nhập | 1. Thêm Backpack<br>2. Thêm Bike Light<br>3. Thêm Bolt T-Shirt | Badge hiện "3" | Cao |
| TC03 | Thường | GioHang_MoGioHang_HienDungSanPhamDaChon | Đã thêm 2 sản phẩm | 1. Bấm biểu tượng giỏ | Trang Cart liệt kê đúng 2 sản phẩm, đúng tên, đúng giá | Cao |
| TC04 | Thường | GioHang_XoaSanPhamTrongGio_BadgeGiam | Giỏ có 2 sản phẩm | 1. Mở giỏ<br>2. Bấm "Remove" một sản phẩm | Sản phẩm biến mất; badge còn "1" | Cao |
| TC05 | Thường | ThanhToan_ThongTinHopLe_DatHangThanhCong | Giỏ có 1 sản phẩm | 1. Mở giỏ → Checkout<br>2. Nhập First/Last/Postal hợp lệ → Continue<br>3. Bấm Finish | Hiện "Thank you for your order!"; giỏ về rỗng | Cao |
| TC06 | Thường | ThanhToan_TrangTongKet_TongTienDung | Giỏ có 2 sản phẩm | 1. Đi tới Checkout Overview | Item total = tổng giá; Total = Item total + Tax | Cao |
| TC07 | Thường | GioHang_TiepTucMuaSam_QuayVeInventory | Đang ở trang Cart | 1. Bấm "Continue Shopping" | Về trang Inventory; badge giữ nguyên | TB |
| TC08 | Thường | ThanhToan_HuyTaiBuocNhapThongTin_VeGioHang | Đang ở Checkout Step One | 1. Bấm "Cancel" | Về trang Cart, sản phẩm còn nguyên | TB |

### Nhóm 2 — Ca biên

| ID | Nhóm | Tên ca test | Tiền điều kiện | Các bước | Kết quả mong đợi | Ưu tiên |
|---|---|---|---|---|---|---|
| TC09 | Biên | GioHang_ThemTatCa6SanPham_BadgeBang6 | Đã đăng nhập | 1. Bấm "Add to cart" cả 6 sản phẩm | Badge "6"; Cart liệt kê đủ 6 | TB |
| TC10 | Biên | GioHang_ThemRoiXoaHet_BadgeBienMat | Đã đăng nhập | 1. Thêm 1 sản phẩm<br>2. Bấm "Remove" | Badge biến mất (không hiện "0") | TB |
| TC11 | Biên | ThanhToan_TenHoMaBuuChinh1KyTu_ThanhCong | Giỏ có 1 sản phẩm | 1. Nhập "A", "B", "1"<br>2. Continue → Finish | Đặt hàng thành công | TB |
| TC12 | Biên | ThanhToan_TruongNhap256KyTu_XuLyDung | Giỏ có 1 sản phẩm | 1. Nhập 256 ký tự vào First Name<br>2. Continue | Hệ thống chấp nhận hoặc báo lỗi rõ ràng, không treo | Thấp |
| TC13 | Biên | ThanhToan_KyTuDacBietVaTiengViet_ThanhCong | Giỏ có 1 sản phẩm | 1. Nhập "Nguyễn @#$", "Văn A %^&", "70000!" | Đặt hàng thành công, không lỗi hiển thị | TB |
| TC14 | Biên | ThanhToan_ChiToanKhoangTrang_BaoLoi | Giỏ có 1 sản phẩm | 1. Nhập khoảng trắng vào cả 3 ô<br>2. Continue | Báo lỗi trường bắt buộc | TB |
| TC15 | Biên | GioHang_LamMoiTrang_GioHangConGiuNguyen | Giỏ có 2 sản phẩm | 1. Nhấn F5 ở trang Cart | Sản phẩm trong giỏ vẫn còn | TB |
| TC16 | Biên | ThanhToan_GioRongBamCheckout_XuLyDung | Giỏ rỗng | 1. Mở giỏ<br>2. Bấm Checkout | Hệ thống chặn không cho checkout giỏ rỗng | Cao |

### Nhóm 3 — Ca lỗi

| ID | Nhóm | Tên ca test | Tiền điều kiện | Các bước | Kết quả mong đợi | Ưu tiên |
|---|---|---|---|---|---|---|
| TC17 | Lỗi | ThanhToan_DeTrongTatCa_BaoLoiTen | Giỏ có 1 sản phẩm | 1. Checkout, để trống 3 ô<br>2. Continue | Lỗi "First Name is required" | Cao |
| TC18 | Lỗi | ThanhToan_DeTrongHo_BaoLoiHo | Giỏ có 1 sản phẩm | 1. Nhập First, bỏ trống Last<br>2. Continue | Lỗi "Last Name is required" | Cao |
| TC19 | Lỗi | ThanhToan_DeTrongMaBuuChinh_BaoLoi | Giỏ có 1 sản phẩm | 1. Nhập First, Last, bỏ trống Postal<br>2. Continue | Lỗi "Postal Code is required" | Cao |
| TC20 | Lỗi | ThanhToan_MaBuuChinhChuCai_BaoLoiDinhDang | Giỏ có 1 sản phẩm | 1. Nhập Postal = "ABCDE"<br>2. Continue | Báo lỗi mã bưu chính không hợp lệ | TB |
| TC21 | Lỗi | ThanhToan_NhapMaGiamGiaSai_BaoLoi | Ở trang Cart/Checkout | 1. Nhập mã giảm giá "SALE50" không tồn tại<br>2. Áp dụng | Thông báo mã không hợp lệ, tổng tiền không đổi | TB |
| TC22 | Lỗi | GioHang_TangSoLuongVuotTonKho_BaoLoi | Sản phẩm trong giỏ | 1. Đổi số lượng thành 999<br>2. Cập nhật | Báo vượt số lượng tồn kho | TB |
| TC23 | Lỗi | ThanhToan_BoChonPhuongThucThanhToan_BaoLoi | Ở bước thanh toán | 1. Không chọn phương thức thanh toán<br>2. Bấm Finish | Báo phải chọn phương thức thanh toán | TB |
| TC24 | Lỗi | ThanhToan_TruyCapTrucTiepURLTongKetKhiChuaNhapThongTin | Đã đăng nhập, giỏ có hàng | 1. Gõ thẳng URL trang Overview<br>2. Enter | Bị chặn hoặc chuyển về bước nhập thông tin | Cao |
| TC25 | Lỗi | GioHang_TruyCapGioHangKhiChuaDangNhap_VeTrangLogin | Chưa đăng nhập | 1. Gõ thẳng URL trang Cart | Chuyển về trang Login kèm thông báo lỗi | Cao |

### Phần AI tự nhận xét cuối bảng

Các ca kém chắc chắn nhất cần người kiểm lại: **TC12** (giới hạn độ dài ô nhập), **TC16** (hành vi khi giỏ rỗng), **TC20** (có kiểm định dạng mã bưu chính hay không). TC21, TC22, TC23 dựa trên kiến thức chung về web bán hàng, chưa chắc trang demo có các chức năng này.

---

## 4. Ghi chú để nộp bài

1. **Tự chạy lại prompt** trên công cụ AI bạn dùng (ChatGPT, Claude, Gemini...), rồi **dán kết quả thật của bạn** vào mục 3 và chụp màn hình lưu vào `screenshots/`. Đề yêu cầu "nguyên văn danh sách AI trả về" và có ảnh hội thoại; bảng ở trên là bản mình soạn để bạn tham khảo và có thể chênh với kết quả AI của bạn. Nếu nộp bản này thì nên nói rõ nguồn.
2. Prompt đã bám đủ 4 thành phần: **Vai trò** (mục 1), **Ngữ cảnh framework** (mục 2, nêu BaseTest, BasePage, `Tim()`, các Page Object có sẵn), **Yêu cầu rõ** (mục 3, 3 nhóm, tối thiểu 5 ca mỗi nhóm, loại trừ đăng nhập), **Định dạng đầu ra** (mục 4, cột, ID, quy tắc đặt tên).
3. Prompt chủ ý **không nói trước** trang có hay không có mã giảm giá, số lượng, phương thức thanh toán. Nhờ vậy bảng có những ca cần đối chiếu và loại bỏ ở **Phần B** (ví dụ TC21, TC22, TC23). Đây là chủ ý để Phần B có việc thật để làm.
4. Gợi ý commit: `docs: them prompt va bo test case gio hang (AI de xuat, chua tham dinh)`.
