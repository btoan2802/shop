# Tài liệu Kiến trúc Hệ thống (System Architecture)

Dự án FlycamStore áp dụng mô hình kiến trúc **MVC (Model-View-Controller)** truyền thống kết hợp với mô hình quản lý trạng thái bằng **Session** và cơ sở dữ liệu quan hệ **SQL Server**.

---

## 1. Thành phần cấu trúc (MVC Pattern)

```mermaid
graph TD
    User([Khách hàng]) -->|HTTP Requests| Controllers[Controllers]
    Controllers -->|Truy vấn / Lưu| DB[(SQL Server DB via EF Core)]
    Controllers -->|Truyền dữ liệu| Views[Views - Razor Engine]
    Views -->|Render HTML/CSS/JS| User
```

- **Entities / Models**: Định nghĩa cấu trúc dữ liệu thực tế lưu trữ trong database (như `User`, `Product`, `Voucher`, `Order`, `OrderDetail`, `ProductAuditLog`).
- **Views**: Giao diện người dùng sử dụng Razor Engine (`.cshtml`) tích hợp Bootstrap 5 và SweetAlert2 để mang lại trải nghiệm mượt mà.
- **Controllers**: Lớp điều hướng và xử lý yêu cầu nghiệp vụ chính. Ví dụ:
  - `HomeController`: Quản lý trang chủ, tìm kiếm từ khóa và lọc danh mục.
  - `ProductController`: Hiển thị danh sách sản phẩm phân trang và trang chi tiết sản phẩm.
  - `CartController`: Quản lý giỏ hàng tạm thời thông qua Session của từng người dùng.
  - `CheckoutController`: Tính toán phí ship, áp mã giảm giá, kiểm tra số dư ví và tạo đơn hàng.
  - `ProfileController`: Quản lý thông tin cá nhân và lịch sử đơn hàng của người dùng.
  - `AdminController`: Các chức năng quản trị hệ thống của Admin/Employee.

---

## 2. Quản lý trạng thái bằng Session (Session State Management)

Do dự án tuân thủ yêu cầu giữ nguyên cơ chế đăng nhập truyền thống, toàn bộ trạng thái phiên làm việc được lưu trong Session phía Server:
- `UserId` (int): ID của người dùng đang đăng nhập.
- `UserName` (string): Tên đăng nhập.
- `RoleId` (int): Role ID phân quyền (1: Admin, 2: Employee, 3: Customer).
- `Balance` (string): Số dư ví tài khoản định dạng tiền tệ.
- `CartCount` (int): Tổng số lượng mặt hàng trong giỏ.
- `Cart_User_{UserId}` (JSON String): Chuỗi JSON lưu trữ danh sách sản phẩm tạm thời trong giỏ của khách hàng.

---

## 3. Các luồng xử lý nghiệp vụ chính (Business Flows)

### A. Luồng Giỏ hàng (Cart Flow)
1. Người dùng bấm **Thêm vào giỏ hàng** hoặc **Mua ngay**.
2. Client gửi request **POST** lên `/Cart/Add/{productId}` kèm **AntiForgeryToken**.
3. Server kiểm tra tồn kho: Nếu sản phẩm hợp lệ, tiến hành thêm hoặc cộng dồn số lượng vào Session `Cart_User_{UserId}`.
4. Trả về JSON thông báo thành công để Client cập nhật badge giỏ hàng trên Header.

### B. Luồng Áp mã giảm giá (Voucher Flow)
Hệ thống hỗ trợ áp song song 2 loại Voucher cùng một lúc:
1. **Product Voucher**: Giảm giá dựa trên tổng tiền hàng (theo % hoặc số tiền mặt, có cận trên MaxDiscountAmount).
2. **Shipping Voucher**: Giảm giá phí vận chuyển trực tiếp (theo % hoặc số tiền ship).
3. Khi Checkout, hệ thống sẽ kiểm tra xem tổng tiền đơn hàng có đạt giá trị tối thiểu `MinOrderAmount` của từng Voucher hay không trước khi áp dụng giảm giá.

### C. Luồng Thanh toán & Trừ kho (Checkout & Stock Flow)
1. Khách hàng điền thông tin người nhận, chọn Tỉnh/Thành để tính toán Phí Vận Chuyển.
2. Bấm **Xác nhận thanh toán** (gửi POST kèm token bảo mật).
3. Server thực hiện kiểm tra tồn kho một lần nữa để tránh tranh chấp dữ liệu (Race Condition).
4. Nếu thanh toán bằng ví tài khoản (`Balance`), kiểm tra số dư ví tài khoản khách hàng có đủ chi trả hay không.
5. Thực hiện trừ số dư ví, trừ số lượng tồn kho (`StockQuantity`), và chuyển trạng thái sản phẩm sang hết hàng nếu số lượng về 0.
6. Lưu thông tin đơn hàng vào bảng `Orders` và các bản ghi sản phẩm snapshot vào bảng `OrderDetails`.
7. Gửi email xác nhận đơn hàng bất đồng bộ ở background.
