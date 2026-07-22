# Sơ đồ quan hệ thực thể (ERD Diagram)

Sơ đồ ERD mô tả các mối quan hệ khoá ngoại (Foreign Keys) giữa các bảng thực thể trong hệ thống cơ sở dữ liệu FlycamStore.

```mermaid
erDiagram
    ROLES ||--o{ USERS : "has many"
    CATEGORIES ||--o{ PRODUCTS : "contains"
    USERS ||--o{ ORDERS : "places"
    ORDERS ||--|{ ORDER_DETAILS : "has many"
    PRODUCTS ||--o{ ORDER_DETAILS : "referenced in"

    ROLES {
        int Id PK
        string Name
        string Description
    }

    USERS {
        int Id PK
        string FullName
        string Email
        string UserName
        string Password
        string Phone
        string Address
        datetime CreatedDate
        int RoleId FK
        decimal Balance
        bool IsActive
    }

    CATEGORIES {
        int Id PK
        string Name
    }

    PRODUCTS {
        int Id PK
        string Name
        decimal Price
        decimal OldPrice
        string ImageUrl
        bool IsFeatured
        bool IsInStock
        int StockQuantity
        string Description
        string Specifications
        string CameraSpec
        string FlightTimeSpec
        string DistanceSpec
        string SensorsSpec
        string WeightSpec
        string WindResistSpec
        int Rating
        int ReviewCount
        int CategoryId FK
    }

    VOUCHERS {
        int Id PK
        string Code
        string Title
        string DiscountType
        decimal DiscountValue
        decimal MinOrderAmount
        decimal MaxDiscountAmount
        datetime ExpiryDate
        bool IsActive
    }

    ORDERS {
        int Id PK
        int UserId FK
        string ReceiverName
        string ReceiverPhone
        string ShippingAddress
        datetime OrderDate
        decimal TotalPrice
        string Status
    }

    ORDER_DETAILS {
        int Id PK
        int OrderId FK
        int ProductId FK
        int Quantity
        decimal UnitPrice
        string ProductName
    }

    PRODUCT_AUDIT_LOGS {
        int Id PK
        int ProductId
        string ProductName
        string ActionType
        int UserId
        string UserName
        datetime ActionDate
        string Details
    }
```
