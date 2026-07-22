# Tài liệu ôn tập Phỏng vấn Lập trình viên Fresher .NET Backend

Tài liệu này tổng hợp các câu hỏi phỏng vấn kỹ thuật xoay quanh dự án **FlycamStore** giúp ứng viên tự tin trả lời trước nhà tuyển dụng.

---

## 1. Các câu hỏi kiến trúc và công nghệ nền tảng

### Câu hỏi 1: Tại sao bạn chọn mô hình ASP.NET Core MVC thay vì Web API + React/Angular?
- **Trả lời**:
  - ASP.NET Core MVC giúp xây dựng nhanh các trang web thương mại điện tử nhỏ gọn, tận dụng công cụ **Razor Engine** để render trực tiếp HTML ở phía Server (Server-Side Rendering - SSR).
  - SSR mang lại lợi thế lớn cho SEO (Tối ưu hóa công cụ tìm kiếm) vì bot của Google/Bing có thể đọc cấu trúc HTML đầy đủ ngay từ lần tải đầu tiên, thay vì phải chạy Javascript như các Single Page Applications (SPA).
  - Phù hợp với nhân sự nhỏ và trung bình khi không cần duy trì 2 dự án Client-Server độc lập.

### Câu hỏi 2: Vai trò của Entity Framework Core trong dự án này là gì? Ưu nhược điểm ra sao?
- **Trả lời**:
  - EF Core đóng vai trò là một **ORM (Object-Relational Mapper)**, giúp ánh xạ các thực thể C# (Entities) thành các bảng trong SQL Server, viết truy vấn cơ sở dữ liệu bằng ngôn ngữ C# (LINQ) thay vì phải tự viết SQL thuần thủ công.
  - **Ưu điểm**: Tăng tốc độ viết code, an toàn trước lỗi cú pháp SQL và SQL Injection nhờ cơ chế tự động tham số hóa dữ liệu (parameterization), hỗ trợ quản lý quan hệ bảng (Foreign Keys) dễ dàng.
  - **Nhược điểm**: Hiệu năng truy vấn có thể kém hơn SQL thuần nếu viết LINQ phức tạp, khó kiểm soát số lượng truy vấn chạy dưới DB (dễ mắc lỗi N+1 query).

### Câu hỏi 3: Hãy giải thích cách bạn sử dụng `.AsNoTracking()` trong các truy vấn EF Core?
- **Trả lời**:
  - `.AsNoTracking()` báo cho EF Core không lưu vết (track) thực thể trả về trong Change Tracker.
  - Chúng ta áp dụng nó cho toàn bộ các truy vấn **chỉ đọc** (ví dụ: hiển thị danh sách sản phẩm, lịch sử đơn hàng, xem chi tiết sản phẩm).
  - **Tác dụng**: Giảm tải bộ nhớ RAM phía Server, tăng tốc độ truy vấn vì EF Core không cần xây dựng trạng thái quản lý đối tượng.

---

## 2. Giải thích nghiệp vụ sâu (Deep-dive Business Logic)

### Câu hỏi 4: Hãy mô tả luồng kiểm soát tồn kho (Stock Management) khi Checkout?
- **Trả lời**:
  1. Khi khách hàng bấm Thanh toán, Server sẽ truy vấn lại cột `StockQuantity` thực tế của từng sản phẩm trong database.
  2. Việc kiểm tra này độc lập với giỏ hàng để tránh trường hợp sản phẩm đã bị người khác mua hết trong lúc khách hàng đang điền thông tin (Race Condition).
  3. Nếu tồn kho đủ: Thực hiện khấu trừ số lượng (`product.StockQuantity -= quantity`), cập nhật `IsInStock = false` nếu kho về 0, tạo đơn hàng và lưu.
  4. Nếu tồn kho không đủ: Huỷ tiến trình giao dịch, trả về thông báo lỗi yêu cầu cập nhật lại giỏ hàng.

### Câu hỏi 5: Tại sao bạn lại lưu trường `ProductName` và `UnitPrice` trong bảng `OrderDetails` thay vì chỉ dùng `ProductId` và liên kết sang bảng `Products`?
- **Trả lời**:
  - Đây là thiết kế **Khử chuẩn hóa (Denormalization)** cần thiết trong thương mại điện tử để lưu giữ **Snapshot (ảnh chụp trạng thái)** của sản phẩm tại thời điểm mua.
  - Nếu trong tương lai, Admin thay đổi tên sản phẩm (ví dụ từ "DJI Mini 3" thành "DJI Mini 3 Pro") hoặc thay đổi giá bán gốc, thông tin trên các hóa đơn cũ đã đặt mua của khách hàng vẫn phải được giữ nguyên vẹn để đối chiếu hóa đơn tài chính và bảo hành.

### Câu hỏi 6: Cách bạn thiết kế Voucher giảm giá sản phẩm và giảm giá Ship đồng thời là gì?
- **Trả lời**:
  - Trong `CheckoutController`, chúng ta cho phép áp dụng song song 2 mã voucher riêng biệt: `ProductVoucherCode` và `ShippingVoucherCode`.
  - Hệ thống phân biệt qua thuộc tính `DiscountType` trong bảng `Vouchers`:
    - `Percent` / `Amount`: Áp dụng giảm tiền hàng.
    - `Shipping` / `ShippingPercent`: Khấu trừ trực tiếp vào Phí ship được tính động.
  - Cả hai đều kiểm tra điều kiện tổng tiền đơn hàng phải lớn hơn `MinOrderAmount` của Voucher thì mới kích hoạt giảm giá.

---

## 3. Đánh đổi kỹ thuật (Trade-offs) và Hạn chế

### Câu hỏi 7: Điểm hạn chế hiện tại của dự án là gì và bạn sẽ nâng cấp gì nếu đưa lên production?
- **Trả lời**:
  1. **Lưu mật khẩu dạng thô**: Dự án đang lưu mật khẩu plaintext để tương thích ngược với dữ liệu mẫu. Để đưa lên production, bắt buộc phải sử dụng thư viện băm mật khẩu bảo mật (ví dụ: Identity PasswordHasher hoặc BCrypt).
  2. **Quản lý phiên đăng nhập thủ công**: Hiện tại đang lưu thông tin đăng nhập trong Session (`RoleId`). Giải pháp tốt hơn là sử dụng **ASP.NET Core Cookie Authentication** kết hợp **Claims-based Authorization** để tận dụng các bộ lọc phân quyền `[Authorize(Roles = "Admin")]` chuẩn hóa của framework.
  3. **Concurrency Control (Tranh chấp tồn kho)**: Khi có hàng ngàn người cùng bấm mua 1 sản phẩm cuối cùng tại một thời điểm, kiểm tra thủ công có thể dẫn đến việc bán quá số lượng kho (Overbooking). Cần nâng cấp áp dụng khoá tối quan trọng (Pessimistic Locking hoặc Optimistic Locking qua DbUpdateConcurrencyException).
