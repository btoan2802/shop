# FlycamStore

FlycamStore là một hệ thống website thương mại điện tử chuyên cung cấp các dòng máy bay không người lái (Flycam) chính hãng từ DJI, Autel, Hubsan và phụ kiện cao cấp. Dự án được phát triển bằng công nghệ **ASP.NET Core 10.0 MVC** hướng tới các tiêu chuẩn thiết kế mã nguồn chuyên nghiệp, sạch sẽ phục vụ phỏng vấn lập trình viên .NET Backend.

---

## 📸 Giao diện ứng dụng

![Homepage Screenshot](https://images.unsplash.com/photo-1527977966376-1c8408f9f108?auto=format&fit=crop&w=1200&q=80)

---

## 🛠️ Tech Stack & Thư viện

- **Framework chính**: .NET 10.0 (ASP.NET Core MVC)
- **Cơ sở dữ liệu**: Microsoft SQL Server
- **ORM**: Entity Framework Core 10.0
- **Frontend**: Bootstrap 5, Bootstrap Icons, SweetAlert2, Chart.js
- **Bảo mật**: CSRF Token Validation, Stored XSS Prevention, Session-based role check
- **Tính năng mở rộng**: Open-API.vn (Đồng bộ danh sách tỉnh thành/quận huyện/phường xã động)

---

## 🏗️ Kiến trúc & Thiết kế hệ thống (Architecture)

Dự án áp dụng mô hình kiến trúc **MVC (Model-View-Controller)** chuẩn hóa của Microsoft:
- **Models**: Chứa định nghĩa các thực thể thực (Entities) ánh xạ trực tiếp xuống SQL Server và các ViewModels phục vụ hiển thị dữ liệu.
- **Views**: Giao diện hiển thị trực quan sử dụng Razor Engine, được tinh chỉnh Responsive, hỗ trợ Toast thông báo và hiệu ứng di chuyển sản phẩm vào giỏ hàng đẹp mắt.
- **Controllers**: Điều hướng yêu cầu, xử lý nghiệp vụ, kiểm tra phân quyền, và giao tiếp với DbContext.
- **Services**: Tách biệt logic gửi Email và quản lý nghiệp vụ tài khoản qua các Mock Service hỗ trợ Dependency Injection.

---

## 🗄️ Thiết kế Cơ sở dữ liệu (Database Schema)

Dự án sử dụng cơ chế EF Core DB Seeder để khởi tạo tự động các bảng:
- `Roles`: Quản lý phân quyền (Admin, Employee, Customer).
- `Users`: Thông tin tài khoản khách hàng và nhân viên kèm số dư ví mua hàng.
- `Categories`: Phân loại sản phẩm (Flycam, Camera, Phụ kiện, Pin & Sạc).
- `Products`: Lưu trữ thông số kỹ thuật chi tiết của Flycam và số lượng tồn kho thực tế.
- `Vouchers`: Quản lý mã giảm giá phân loại theo phần trăm sản phẩm hoặc giảm giá ship.
- `Orders` & `OrderDetails`: Lưu trữ thông tin thanh toán, địa chỉ người nhận và lịch sử chi tiết từng mặt hàng đã mua.
- `ProductAuditLogs`: Theo dõi vết hành động Thêm/Sửa/Xóa sản phẩm của Admin/Employee để đảm bảo tính minh bạch.

---

## 🔑 Tài khoản kiểm thử (Test Accounts)

Hệ thống được tự động seed sẵn các tài khoản sau khi chạy lần đầu:

| Vai trò | Tên đăng nhập | Mật khẩu | Chức năng chính |
|:---|:---|:---|:---|
| **Admin** | `admin` | `admin` | Toàn quyền quản trị: CRUD sản phẩm, Voucher, User, xem Logs |
| **Employee** | `employee` | `employee` | Quản lý sản phẩm, xem danh sách sản phẩm |
| **Customer** | `customer` | `customer` | Đặt hàng, áp voucher, xem lịch sử đơn hàng, nạp tiền ví |

---

## 🚀 Hướng dẫn chạy dự án

### 1. Yêu cầu hệ thống
- .NET 10.0 SDK trở lên
- SQL Server LocalDB hoặc SQL Server Express

### 2. Cấu hình Connection String
Mở file `appsettings.json` và điều chỉnh chuỗi kết nối SQL Server cho phù hợp:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=FlycamStoreDb;Trusted_Connection=True;MultipleActiveResultSets=true"
  }
}
```

### 3. Chạy lệnh khởi động
Mở Terminal tại thư mục dự án và chạy các lệnh:
```bash
# Phục hồi packages
dotnet restore

# Chạy ứng dụng (Hệ thống tự động Seed dữ liệu Roles, Users, Products và Vouchers khi chạy)
dotnet run
```
Truy cập ứng dụng tại địa chỉ: `http://localhost:5193` hoặc `https://localhost:7169`.

---

## 📂 Cấu trúc thư mục

```text
├── Controllers/       # Điều hướng xử lý các Requests
├── Models/            # Thực thể Database và các ViewModels
├── Services/          # Interfaces và Lớp dịch vụ (DbSeeder, Email, User)
├── Views/             # Razor Views (.cshtml) chia theo các module
├── wwwroot/           # Tài nguyên tĩnh: CSS, JS, hình ảnh sản phẩm
├── Program.cs         # Cấu hình Services, Middleware và Pipeline khởi chạy
└── appsettings.json   # Cấu hình môi trường và Connection String
```

---

## 📄 License
Dự án được phân phối dưới giấy phép MIT License.

---

## ✉️ Thông tin liên hệ
- **Họ và tên**: Nguyễn Bảo Toàn
- **Email**: btoandevelop@gmail.com
- **GitHub**: [btoan2802](https://github.com/btoan2802)
