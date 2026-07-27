using Microsoft.EntityFrameworkCore;
using Web.Models;

namespace Web.Services
{
    public static class DbSeeder
    {
        public static void SeedData(AppDbContext context)
        {
            try
            {
                context.Database.EnsureCreated();

                // Safely add MaxDiscountAmount column to Vouchers table if it doesn't exist
                try
                {
                    context.Database.ExecuteSqlRaw(
                        "IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('[Vouchers]') AND name = 'MaxDiscountAmount') " +
                        "ALTER TABLE [Vouchers] ADD [MaxDiscountAmount] decimal(18,2) NULL;"
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error adding MaxDiscountAmount column: " + ex.Message);
                }

                // Safely create OrderDetails table if it doesn't exist
                try
                {
                    context.Database.ExecuteSqlRaw(
                        "IF OBJECT_ID('[OrderDetails]', 'U') IS NULL " +
                        "CREATE TABLE [OrderDetails] (" +
                        "  [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY," +
                        "  [OrderId] INT NOT NULL," +
                        "  [ProductId] INT NOT NULL," +
                        "  [Quantity] INT NOT NULL," +
                        "  [UnitPrice] DECIMAL(18,2) NOT NULL," +
                        "  [ProductName] NVARCHAR(MAX) NOT NULL," +
                        "  CONSTRAINT [FK_OrderDetails_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE CASCADE," +
                        "  CONSTRAINT [FK_OrderDetails_Products_ProductId] FOREIGN KEY ([ProductId]) REFERENCES [Products] ([Id]) ON DELETE CASCADE" +
                        ");"
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error creating OrderDetails table: " + ex.Message);
                }


                // Create ChatMessages table if not exists
                try
                {
                    context.Database.ExecuteSqlRaw(
                        "IF OBJECT_ID('[ChatMessages]', 'U') IS NULL " +
                        "CREATE TABLE [ChatMessages] (" +
                        "  [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY," +
                        "  [SenderId] INT NOT NULL," +
                        "  [SenderName] NVARCHAR(MAX) NOT NULL," +
                        "  [ReceiverId] INT NULL," +
                        "  [Message] NVARCHAR(MAX) NOT NULL," +
                        "  [SentDate] DATETIME2 NOT NULL," +
                        "  [IsFromCustomer] BIT NOT NULL," +
                        "  [IsRead] BIT NOT NULL DEFAULT 0" +
                        ");"
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error creating ChatMessages table: " + ex.Message);
                }

                // Add IsRead column if table exists but column is missing
                try
                {
                    context.Database.ExecuteSqlRaw(
                        "IF OBJECT_ID('[ChatMessages]', 'U') IS NOT NULL AND COL_LENGTH('[ChatMessages]', 'IsRead') IS NULL " +
                        "ALTER TABLE [ChatMessages] ADD [IsRead] BIT NOT NULL DEFAULT 0;"
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error altering ChatMessages table for IsRead: " + ex.Message);
                }
                // Safely seed default Roles
                try
                {
                    context.Database.ExecuteSqlRaw(
                        "IF NOT EXISTS (SELECT * FROM [Roles] WHERE [Id] = 1) " +
                        "BEGIN " +
                        "  SET IDENTITY_INSERT [Roles] ON; " +
                        "  INSERT INTO [Roles] ([Id], [Name], [Description]) VALUES (1, 'Admin', 'System Administrator'); " +
                        "  INSERT INTO [Roles] ([Id], [Name], [Description]) VALUES (2, 'Employee', 'Staff member'); " +
                        "  INSERT INTO [Roles] ([Id], [Name], [Description]) VALUES (3, 'Customer', 'Regular Customer'); " +
                        "  SET IDENTITY_INSERT [Roles] OFF; " +
                        "END"
                    );
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error seeding Roles: " + ex.Message);
                }

                // Safely seed default Admin user
                if (!context.Users.Any(x => x.UserName == "admin"))
                {
                    context.Users.Add(new User
                    {
                        FullName = "Administrator",
                        Email = "admin@flycamstore.com",
                        UserName = "admin",
                        Password = "admin",
                        Phone = "0900000001",
                        Address = "TP. Há»“ ChÃ­ Minh",
                        CreatedDate = DateTime.Now,
                        RoleId = 1,
                        Balance = 1999990000m,
                        IsActive = true
                    });
                    context.SaveChanges();
                }

                // 1. Ensure Categories exist
                if (!context.Categories.Any())
                {
                    context.Categories.AddRange(
                        new Category { Id = 1, Name = "Flycam" },
                        new Category { Id = 2, Name = "Camera" },
                        new Category { Id = 3, Name = "Phá»¥ Kiá»‡n" },
                        new Category { Id = 4, Name = "Pin & Sáº¡c" }
                    );
                    context.SaveChanges();
                }

                // Ensure Vouchers exist
                if (!context.Vouchers.Any())
                {
                    context.Vouchers.AddRange(
                        new Voucher { Code = "FLYCAM2026", Title = "Giáº£m 10% Ä‘Æ¡n hÃ ng Flycam (Tá»‘i Ä‘a 500.000 VNÄ)", DiscountType = "Percent", DiscountValue = 10, MinOrderAmount = 1000000, MaxDiscountAmount = 500000, IsActive = true, ExpiryDate = DateTime.Now.AddMonths(6) },
                        new Voucher { Code = "DJI100K", Title = "Giáº£m 100.000 VNÄ trá»±c tiáº¿p", DiscountType = "Amount", DiscountValue = 100000, MinOrderAmount = 500000, IsActive = true, ExpiryDate = DateTime.Now.AddMonths(6) },
                        new Voucher { Code = "FREESHIP50K", Title = "Miá»…n phÃ­ váº­n chuyá»ƒn (Trá»« 50.000 VNÄ ship)", DiscountType = "Shipping", DiscountValue = 50000, MinOrderAmount = 300000, IsActive = true, ExpiryDate = DateTime.Now.AddMonths(6) },
                        new Voucher { Code = "SHIP50PCT", Title = "Giáº£m 50% phÃ­ váº­n chuyá»ƒn", DiscountType = "ShippingPercent", DiscountValue = 50, MinOrderAmount = 500000, IsActive = true, ExpiryDate = DateTime.Now.AddMonths(6) }
                    );
                    context.SaveChanges();
                }
                else
                {
                    // Safely update FLYCAM2026 voucher if it already exists to set maximum discount cap for testing
                    var flycamVoucher = context.Vouchers.FirstOrDefault(x => x.Code == "FLYCAM2026");
                    if (flycamVoucher != null)
                    {
                        flycamVoucher.Title = "Giáº£m 10% Ä‘Æ¡n hÃ ng Flycam (Tá»‘i Ä‘a 500.000 VNÄ)";
                        flycamVoucher.MaxDiscountAmount = 500000m;
                        context.SaveChanges();
                    }
                }

                // 2. List of 22 Products with matching image paths /images/products/flycam1.png .. flycam22.png
                var sampleProducts = new List<Product>
                {
                    new Product { Id = 1, Name = "DJI Mini 4 Pro", Price = 18900000, OldPrice = 21900000, ImageUrl = "/images/products/flycam1.png", IsFeatured = true, IsInStock = true, Rating = 5, ReviewCount = 128, CategoryId = 1 },
                    new Product { Id = 2, Name = "DJI Air 3", Price = 28900000, OldPrice = 31900000, ImageUrl = "/images/products/flycam2.png", IsFeatured = true, IsInStock = true, Rating = 5, ReviewCount = 96, CategoryId = 1 },
                    new Product { Id = 3, Name = "DJI Neo", Price = 9900000, OldPrice = 11900000, ImageUrl = "/images/products/flycam3.png", IsFeatured = true, IsInStock = true, Rating = 4, ReviewCount = 58, CategoryId = 1 },
                    new Product { Id = 4, Name = "DJI Mavic 3 Classic", Price = 36900000, OldPrice = 39900000, ImageUrl = "/images/products/flycam4.png", IsFeatured = true, IsInStock = true, Rating = 5, ReviewCount = 221, CategoryId = 1 },
                    new Product { Id = 5, Name = "DJI Avata 2 Pro", Price = 24900000, OldPrice = 27900000, ImageUrl = "/images/products/flycam5.png", IsFeatured = true, IsInStock = true, Rating = 5, ReviewCount = 84, CategoryId = 1 },
                    new Product { Id = 6, Name = "DJI Mini 3 Standard", Price = 13900000, OldPrice = 15900000, ImageUrl = "/images/products/flycam6.png", IsFeatured = true, IsInStock = true, Rating = 5, ReviewCount = 112, CategoryId = 1 },
                    new Product { Id = 7, Name = "DJI Air 2S Combo", Price = 22900000, OldPrice = 25900000, ImageUrl = "/images/products/flycam7.png", IsFeatured = true, IsInStock = true, Rating = 5, ReviewCount = 74, CategoryId = 1 },
                    new Product { Id = 8, Name = "DJI Inspire 3 Cinema", Price = 299000000, OldPrice = 319000000, ImageUrl = "/images/products/flycam8.png", IsFeatured = true, IsInStock = true, Rating = 5, ReviewCount = 19, CategoryId = 1 },
                    new Product { Id = 9, Name = "DJI Mavic 3 Enterprise", Price = 89000000, OldPrice = 95000000, ImageUrl = "/images/products/flycam9.png", IsFeatured = false, IsInStock = true, Rating = 5, ReviewCount = 35, CategoryId = 1 },
                    new Product { Id = 10, Name = "DJI Mavic 3 Pro Cine", Price = 49900000, OldPrice = 53900000, ImageUrl = "/images/products/flycam10.png", IsFeatured = true, IsInStock = true, Rating = 5, ReviewCount = 89, CategoryId = 1 },
                    new Product { Id = 11, Name = "DJI Air 3 Fly More Combo", Price = 34900000, OldPrice = 37900000, ImageUrl = "/images/products/flycam11.png", IsFeatured = true, IsInStock = true, Rating = 5, ReviewCount = 142, CategoryId = 1 },
                    new Product { Id = 12, Name = "DJI Mini 3 Pro Smart RC", Price = 21900000, OldPrice = 23900000, ImageUrl = "/images/products/flycam12.png", IsFeatured = false, IsInStock = true, Rating = 5, ReviewCount = 67, CategoryId = 1 },
                    new Product { Id = 13, Name = "DJI Matrice 30T Thermal", Price = 189000000, OldPrice = 199000000, ImageUrl = "/images/products/flycam13.png", IsFeatured = true, IsInStock = true, Rating = 5, ReviewCount = 12, CategoryId = 1 },
                    new Product { Id = 14, Name = "DJI Avata Explorer Combo", Price = 28900000, OldPrice = 31900000, ImageUrl = "/images/products/flycam14.png", IsFeatured = false, IsInStock = true, Rating = 5, ReviewCount = 95, CategoryId = 1 },
                    new Product { Id = 15, Name = "Pin Flycam DJI Mini 4 Pro Smart", Price = 2290000, OldPrice = 2490000, ImageUrl = "/images/products/flycam15.png", IsFeatured = false, IsInStock = true, Rating = 5, ReviewCount = 210, CategoryId = 4 },
                    new Product { Id = 16, Name = "Bá»™ CÃ¡nh Quáº¡t DJI Mavic 3 Classic", Price = 590000, OldPrice = 690000, ImageUrl = "/images/products/flycam16.png", IsFeatured = false, IsInStock = true, Rating = 5, ReviewCount = 180, CategoryId = 3 },
                    new Product { Id = 17, Name = "KÃ­nh Thá»±c Táº¿ áº¢o DJI Goggles 2", Price = 15900000, OldPrice = 17900000, ImageUrl = "/images/products/flycam17.png", IsFeatured = true, IsInStock = true, Rating = 5, ReviewCount = 43, CategoryId = 3 },
                    new Product { Id = 18, Name = "Tay Äiá»u Khiá»ƒn DJI RC 2 Smart", Price = 8900000, OldPrice = 9900000, ImageUrl = "/images/products/flycam18.png", IsFeatured = false, IsInStock = true, Rating = 5, ReviewCount = 78, CategoryId = 3 },
                    new Product { Id = 19, Name = "Balo Chá»‘ng NÆ°á»›c Flycam Professional", Price = 1490000, OldPrice = 1890000, ImageUrl = "/images/products/flycam19.png", IsFeatured = false, IsInStock = true, Rating = 5, ReviewCount = 115, CategoryId = 3 },
                    new Product { Id = 20, Name = "Bá»™ Lá»c KÃ­nh ND Filter DJI Air 3", Price = 1890000, OldPrice = 2190000, ImageUrl = "/images/products/flycam20.png", IsFeatured = false, IsInStock = true, Rating = 5, ReviewCount = 54, CategoryId = 3 },
                    new Product { Id = 21, Name = "Sáº¡c Nhanh 100W DJI Charging Hub", Price = 1990000, OldPrice = 2290000, ImageUrl = "/images/products/flycam21.png", IsFeatured = false, IsInStock = true, Rating = 5, ReviewCount = 132, CategoryId = 4 },
                    new Product { Id = 22, Name = "DJI FPV Racing Drone Combo", Price = 24900000, OldPrice = 27900000, ImageUrl = "/images/products/flycam22.png", IsFeatured = true, IsInStock = true, Rating = 5, ReviewCount = 166, CategoryId = 1 }
                };

                foreach (var p in sampleProducts)
                {
                    var existing = context.Products.FirstOrDefault(x => x.Id == p.Id);
                    if (existing != null)
                    {
                        existing.ImageUrl = p.ImageUrl;
                        if (existing.StockQuantity <= 0) existing.StockQuantity = 15;
                        if (string.IsNullOrEmpty(existing.Description))
                        {
                            existing.Description = $"Sáº£n pháº©m {existing.Name} chÃ­nh hÃ£ng tháº¿ há»‡ má»›i, trang bá»‹ cáº£m biáº¿n gÃ³c rá»™ng 4K sáº¯c nÃ©t, cÃ´ng nghá»‡ truyá»n sÃ³ng O4 truyá»n dáº«n xa, thá»i gian bay vÆ°á»£t trá»™i vÃ  há»‡ thá»‘ng an toÃ n Ä‘a hÆ°á»›ng.";
                        }
                        if (string.IsNullOrEmpty(existing.CameraSpec)) existing.CameraSpec = "4K HDR Äiá»‡n áº£nh (48MP)";
                        if (string.IsNullOrEmpty(existing.FlightTimeSpec)) existing.FlightTimeSpec = "Khoáº£ng 34 - 45 PhÃºt";
                        if (string.IsNullOrEmpty(existing.DistanceSpec)) existing.DistanceSpec = "18 - 20 km";
                        if (string.IsNullOrEmpty(existing.SensorsSpec)) existing.SensorsSpec = "Cáº£m biáº¿n va cháº¡m Ä‘a hÆ°á»›ng APAS 5.0";
                        if (string.IsNullOrEmpty(existing.WeightSpec)) existing.WeightSpec = "DÆ°á»›i 249 gram";
                        if (string.IsNullOrEmpty(existing.WindResistSpec)) existing.WindResistSpec = "Cáº¥p 5 (10.7 m/s)";
                    }
                    else
                    {
                        p.StockQuantity = 15;
                        p.Description = $"Sáº£n pháº©m {p.Name} chÃ­nh hÃ£ng tháº¿ há»‡ má»›i, trang bá»‹ cáº£m biáº¿n gÃ³c rá»™ng 4K sáº¯c nÃ©t, cÃ´ng nghá»‡ truyá»n sÃ³ng O4 truyá»n dáº«n xa, thá»i gian bay vÆ°á»£t trá»™i vÃ  há»‡ thá»‘ng an toÃ n Ä‘a hÆ°á»›ng.";
                        p.CameraSpec = "4K HDR Äiá»‡n áº£nh (48MP)";
                        p.FlightTimeSpec = "Khoáº£ng 34 - 45 PhÃºt";
                        p.DistanceSpec = "18 - 20 km";
                        p.SensorsSpec = "Cáº£m biáº¿n va cháº¡m Ä‘a hÆ°á»›ng APAS 5.0";
                        p.WeightSpec = "DÆ°á»›i 249 gram";
                        p.WindResistSpec = "Cáº¥p 5 (10.7 m/s)";
                        context.Products.Add(p);
                    }
                }

                context.SaveChanges();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Seeding error: " + ex.Message);
            }
        }
    }
}


