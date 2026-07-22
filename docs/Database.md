# Tài liệu Cơ sở dữ liệu (Database Schema)

Hệ thống FlycamStore sử dụng cơ sở dữ liệu quan hệ **Microsoft SQL Server**. Các bảng được tự động ánh xạ thông qua Entity Framework Core (Code First).

---

## 1. Danh sách các bảng dữ liệu

### Bảng 1: `Roles` (Quản lý phân quyền)
- **Id** (int, Primary Key, Identity): Mã định danh quyền.
- **Name** (nvarchar(max)): Tên quyền (Admin, Employee, Customer).
- **Description** (nvarchar(max)): Mô tả quyền hạn.

### Bảng 2: `Users` (Quản lý người dùng)
- **Id** (int, Primary Key, Identity): Mã định danh người dùng.
- **FullName** (nvarchar(max)): Họ và tên đầy đủ.
- **Email** (nvarchar(max)): Địa chỉ email.
- **UserName** (nvarchar(max)): Tên đăng nhập hệ thống.
- **Password** (nvarchar(max)): Mật khẩu tài khoản (Văn bản thuần theo cấu trúc cũ của dự án).
- **Phone** (nvarchar(max)): Số điện thoại.
- **Address** (nvarchar(max)): Địa chỉ giao hàng mặc định.
- **CreatedDate** (datetime2): Ngày đăng ký tài khoản.
- **RoleId** (int, Foreign Key -> `Roles.Id`): Mã quyền.
- **Balance** (decimal(18,2)): Số dư ví tài khoản mua hàng.
- **IsActive** (bool): Trạng thái hoạt động (true = Đang hoạt động, false = Bị khóa).

### Bảng 3: `Categories` (Danh mục sản phẩm)
- **Id** (int, Primary Key, Identity): Mã danh mục.
- **Name** (nvarchar(max)): Tên danh mục (Flycam, Phụ kiện...).

### Bảng 4: `Products` (Sản phẩm Flycam)
- **Id** (int, Primary Key, Identity): Mã sản phẩm.
- **Name** (nvarchar(max)): Tên sản phẩm Flycam.
- **Price** (decimal(18,2)): Giá bán hiện tại.
- **OldPrice** (decimal(18,2)): Giá niêm yết cũ (dùng để hiển thị phần trăm giảm giá).
- **ImageUrl** (nvarchar(max)): Đường dẫn tệp ảnh sản phẩm.
- **IsFeatured** (bool): Đánh dấu sản phẩm nổi bật hiển thị ở trang chủ.
- **IsInStock** (bool): Trạng thái hiển thị còn hàng trên giao diện.
- **StockQuantity** (int): Số lượng tồn kho thực tế trong kho.
- **Description** (nvarchar(max)): Mô tả sản phẩm.
- **Specifications** (nvarchar(max)): Thông số kỹ thuật chung.
- **CameraSpec** (nvarchar(max)): Thông số Camera snapshot.
- **FlightTimeSpec** (nvarchar(max)): Thời gian bay snapshot.
- **DistanceSpec** (nvarchar(max)): Khoảng cách truyền dẫn hình ảnh.
- **SensorsSpec** (nvarchar(max)): Hệ thống cảm biến.
- **WeightSpec** (nvarchar(max)): Trọng lượng thiết bị.
- **WindResistSpec** (nvarchar(max)): Cấp độ kháng gió.
- **Rating** (int): Điểm số đánh giá (từ 1 đến 5 sao).
- **ReviewCount** (int): Số lượng lượt đánh giá thực tế.
- **CategoryId** (int, Foreign Key -> `Categories.Id`): Mã danh mục sản phẩm.

### Bảng 5: `Vouchers` (Chương trình khuyến mãi)
- **Id** (int, Primary Key, Identity): Mã voucher.
- **Code** (nvarchar(max)): Mã code viết hoa dùng để áp dụng (ví dụ: `FLYCAM2026`).
- **Title** (nvarchar(max)): Tiêu đề hiển thị chương trình khuyến mãi.
- **DiscountType** (nvarchar(max)): Loại giảm giá (`Percent` - phần trăm đơn, `Amount` - số tiền mặt, `Shipping` - giảm tiền ship cố định, `ShippingPercent` - giảm ship theo %).
- **DiscountValue** (decimal(18,2)): Giá trị giảm giá.
- **MinOrderAmount** (decimal(18,2)): Giá trị đơn tối thiểu để áp dụng mã.
- **MaxDiscountAmount** (decimal(18,2), Nullable): Số tiền giảm tối đa (đối với mã giảm giá phần trăm).
- **ExpiryDate** (datetime2): Ngày hết hạn.
- **IsActive** (bool): Trạng thái kích hoạt.

### Bảng 6: `Orders` (Đơn hàng mua sắm)
- **Id** (int, Primary Key, Identity): Mã đơn hàng.
- **UserId** (int, Foreign Key -> `Users.Id`): ID khách hàng đặt mua.
- **ReceiverName** (nvarchar(max)): Tên người nhận hàng.
- **ReceiverPhone** (nvarchar(max)): Số điện thoại người nhận.
- **ShippingAddress** (nvarchar(max)): Địa chỉ giao hàng chi tiết của đơn này.
- **OrderDate** (datetime2): Ngày giờ tạo đơn hàng.
- **TotalPrice** (decimal(18,2)): Tổng số tiền thanh toán thực tế của đơn hàng (sau khi cộng ship và trừ voucher).
- **Status** (nvarchar(max)): Trạng thái thanh toán/giao hàng (Chờ xử lý, Đã thanh toán, Chờ chuyển khoản, Đã hủy...).

### Bảng 7: `OrderDetails` (Sản phẩm chi tiết trong đơn hàng)
- **Id** (int, Primary Key, Identity): Mã chi tiết đơn.
- **OrderId** (int, Foreign Key -> `Orders.Id` ON DELETE CASCADE): Mã đơn hàng liên quan.
- **ProductId** (int, Foreign Key -> `Products.Id` ON DELETE CASCADE): Mã sản phẩm.
- **Quantity** (int): Số lượng đặt mua của mặt hàng này.
- **UnitPrice** (decimal(18,2)): Giá bán snapshot của sản phẩm tại thời điểm mua.
- **ProductName** (nvarchar(max)): Tên sản phẩm snapshot tại thời điểm mua (để bảo toàn thông tin lịch sử khi tên sản phẩm gốc bị thay đổi).

### Bảng 8: `ProductAuditLogs` (Nhật ký thay đổi sản phẩm)
- **Id** (int, Primary Key, Identity): Mã log.
- **ProductId** (int): ID sản phẩm bị tác động.
- **ProductName** (nvarchar(max)): Tên sản phẩm.
- **ActionType** (nvarchar(max)): Loại hành động tác động (`CREATE`, `UPDATE`, `DELETE`).
- **UserId** (int): ID của Admin/Employee thực hiện.
- **UserName** (nvarchar(max)): Tên người thực hiện.
- **ActionDate** (datetime2): Ngày giờ thực hiện.
- **Details** (nvarchar(max)): Mô tả chi tiết các trường thay đổi (ví dụ: cập nhật từ giá cũ sang giá mới, tăng số lượng kho).
