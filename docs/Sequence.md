# Sơ đồ tuần tự (Sequence Diagrams)

Tài liệu này biểu diễn luồng tương tác giữa Trình duyệt (Client), Bộ điều khiển (Controller), Cơ sở dữ liệu (Database via EF Core DBContext) và Session của hệ thống FlycamStore.

---

## 1. Luồng đăng nhập (Login Flow)

```mermaid
sequenceDiagram
    autonumber
    actor User as Khách hàng / Admin
    participant Client as Trình duyệt (View)
    participant AccountCtrl as AccountController
    participant DB as SQL Server (EF Core)
    participant Session as Session State

    User->>Client: Nhập Username & Password, bấm Đăng nhập
    Client->>AccountCtrl: Gửi POST /Account/Login (model)
    AccountCtrl->>DB: Query User matching Username & Password
    DB-->>AccountCtrl: Trả về thực thể User (hoặc null)
    
    alt User tồn tại và IsActive == true
        AccountCtrl->>Session: Set UserId, UserName, RoleId, Balance
        AccountCtrl-->>Client: Redirect sang trang Home/Index
        Client-->>User: Hiển thị giao diện đã đăng nhập kèm số dư ví
    else User không tồn tại hoặc bị khóa
        AccountCtrl-->>Client: Trả về Login View kèm thông điệp báo lỗi
        Client-->>User: Hiển thị thông báo "Sai tài khoản hoặc mật khẩu"
    end
```

---

## 2. Luồng thanh toán & Tạo đơn hàng (Checkout & Create Order Flow)

```mermaid
sequenceDiagram
    autonumber
    actor User as Khách hàng
    participant Client as Trình duyệt (View)
    participant CheckoutCtrl as CheckoutController
    participant DB as SQL Server (EF Core)
    participant Session as Session State
    participant Email as Email Service (Background Task)

    User->>Client: Điền thông tin giao hàng, chọn voucher, bấm Xác nhận
    Client->>CheckoutCtrl: Gửi POST /Checkout/ProcessOrder (model)
    
    rect rgb(240, 248, 255)
        Note over CheckoutCtrl,DB: Xác thực tồn kho (Stock Validation)
        CheckoutCtrl->>DB: Query Product StockQuantity của các items
        DB-->>CheckoutCtrl: Trả về StockQuantity thực tế
    end

    alt Tồn kho hợp lệ (StockQuantity >= Quantity đặt)
        CheckoutCtrl->>Session: Lấy UserId & Thông tin User
        CheckoutCtrl->>DB: Khấu trừ ví tài khoản User.Balance (nếu dùng ví)
        CheckoutCtrl->>DB: Tạo bản ghi Order & OrderDetails
        CheckoutCtrl->>DB: Trừ StockQuantity của Product
        DB-->>CheckoutCtrl: SaveChanges() thành công
        
        CheckoutCtrl->>Session: Clear Cart_User_{UserId} & Reset CartCount = 0
        CheckoutCtrl->>Email: Gửi Email xác nhận đơn hàng (Task.Run)
        CheckoutCtrl-->>Client: Redirect sang /Checkout/Success
        Client-->>User: Hiển thị hóa đơn đặt hàng thành công
    else Hết hàng hoặc không đủ tồn kho
        CheckoutCtrl-->>Client: Trả về Checkout Index kèm thông điệp báo lỗi
        Client-->>User: Hiển thị "Sản phẩm không đủ tồn kho, vui lòng cập nhật lại"
    end
```

---

## 3. Luồng khách hàng Hủy đơn (Cancel Order Flow)

```mermaid
sequenceDiagram
    autonumber
    actor User as Khách hàng
    participant Client as Trình duyệt (Orders View)
    participant ProfileCtrl as ProfileController
    participant DB as SQL Server (EF Core)
    participant Session as Session State

    User->>Client: Bấm "Hủy đơn" tại đơn hàng chờ xử lý
    Client->>ProfileCtrl: Gửi POST /Profile/CancelOrder (id) kèm CSRF Token
    ProfileCtrl->>DB: Query Order theo Id và UserId
    DB-->>ProfileCtrl: Trả về thông tin đơn hàng

    alt Trạng thái đơn được phép hủy (Chờ xử lý, Chờ thanh toán)
        ProfileCtrl->>DB: Lấy chi tiết OrderDetails
        DB-->>ProfileCtrl: Danh sách các mặt hàng đã mua
        Note over ProfileCtrl,DB: Hoàn trả tồn kho (Restore Stock)
        ProfileCtrl->>DB: Tăng StockQuantity của từng Product trong đơn
        
        alt Đơn hàng đã thanh toán qua ví tài khoản
            ProfileCtrl->>DB: Cộng lại tổng tiền đơn hàng vào User.Balance
            ProfileCtrl->>Session: Cập nhật lại Balance hiển thị trên Header
        end
        
        ProfileCtrl->>DB: Cập nhật Order.Status = "Đã hủy"
        DB-->>ProfileCtrl: SaveChanges() thành công
        ProfileCtrl-->>Client: Redirect sang /Profile/Orders kèm SuccessMessage
        Client-->>User: Hiển thị thông báo "Hủy đơn hàng thành công!"
    else Trạng thái không hợp lệ (Đã giao hàng, Hoàn thành)
        ProfileCtrl-->>Client: Redirect sang /Profile/Orders kèm ErrorMessage
        Client-->>User: Hiển thị "Không thể hủy đơn hàng ở trạng thái hiện tại"
    end
```

---

## 4. Luồng ghi nhật ký thay đổi sản phẩm (Audit Logging Flow)

```mermaid
sequenceDiagram
    autonumber
    actor Admin as Quản trị viên
    participant Client as Trình duyệt (Admin Area)
    participant AdminCtrl as AdminController
    participant DB as SQL Server (EF Core)

    Admin->>Client: Chỉnh sửa thông số / số lượng kho sản phẩm, bấm Lưu
    Client->>AdminCtrl: Gửi POST /Admin/EditProduct (model)
    AdminCtrl->>DB: Lưu các thay đổi của Product
    
    Note over AdminCtrl,DB: Tạo bản ghi Nhật ký thay đổi (Audit Log)
    AdminCtrl->>DB: Tạo mới ProductAuditLog (ProductId, ActionType='UPDATE', Details='Cập nhật giá từ X sang Y...')
    DB-->>AdminCtrl: SaveChanges() thành công
    AdminCtrl-->>Client: Redirect sang /Admin/Products
    Client-->>Admin: Hiển thị thông báo lưu thành công
```
