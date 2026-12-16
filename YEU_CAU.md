# Danh sách yêu cầu – Cửa hàng vật phẩm (GAM106 – Đề thi Buổi 1)

Mỗi dòng là một điều kiện kiểm được, kèm nơi xử lý trong code.

## CSDL và dữ liệu mẫu

| Mã | Yêu cầu | Nơi xử lý |
|---|---|---|
| YC-01 | Bảng `Player`: PlayerId (PK), Username varchar(20) unique, DisplayName (50), PasswordHash varchar(255), Gold, Role varchar(10), IsLocked | Models/Player.cs, Data/AppDbContext.cs |
| YC-02 | Bảng `Item`: ItemId (PK), ItemName (50) unique, Type varchar(10), Price, Stock, IsActive | Models/Item.cs, Data/AppDbContext.cs |
| YC-03 | Bảng `Inventory`: khóa chính ghép (PlayerId, ItemId), FK tới Player và Item, Quantity | Models/Inventory.cs, Data/AppDbContext.cs |
| YC-04 | Bảng `Purchase`: PurchaseId (PK), FK PlayerId, ItemId, Quantity, UnitPrice, TotalPrice, CreatedAt | Models/Purchase.cs, Data/AppDbContext.cs |
| YC-05 | Chỉ thêm cột phục vụ thu hồi token: `Player.TokenVersion` | Models/Player.cs |
| YC-06 | CSDL tạo bằng Migration, tự Migrate khi khởi động | Data/DbSeeder.cs, Migrations/ |
| YC-07 | Seed: 1 Admin `admin`, 5 người chơi, 8 vật phẩm đủ 3 loại; ≥1 ngừng bán, ≥1 hết hàng | Data/DbSeeder.cs |
| YC-08 | Seed: ≥2 người chơi có đồ trong kho, lịch sử mua khớp kho | Data/DbSeeder.cs |
| YC-09 | Mật khẩu mặc định `Abc@123`, mỗi người chơi 1000 Gold | Data/DbSeeder.cs |

## Tài khoản

| Mã | Yêu cầu | Nơi xử lý |
|---|---|---|
| YC-10 | Đăng ký: Username 4–20 ký tự, chỉ chữ không dấu và số | DTOs/AuthDtos.cs (RegularExpression) |
| YC-11 | Username không trùng, không phân biệt hoa thường → 409 | Services/AuthService.cs RegisterAsync |
| YC-12 | Mật khẩu ≥ 6 ký tự; DisplayName bắt buộc, ≤ 50 ký tự | DTOs/AuthDtos.cs |
| YC-13 | Tài khoản mới Role = Player, Gold = 1000 | Services/AuthService.cs RegisterAsync |
| YC-14 | Đăng nhập sai tài khoản / mật khẩu → 401 | Services/AuthService.cs LoginAsync |
| YC-15 | Tài khoản bị khóa → "Tài khoản đã bị khóa" | Services/AuthService.cs LoginAsync |
| YC-16 | Xem thông tin: Username, DisplayName, Gold, Role, tổng Quantity trong kho | Services/AuthService.cs GetProfileAsync |
| YC-17 | Đổi mật khẩu: đúng mật khẩu hiện tại, mới ≥ 6 ký tự, khác mật khẩu cũ | Services/AuthService.cs ChangePasswordAsync |
| YC-18 | Đăng xuất | Controllers/AuthController.cs, Services/AuthService.cs LogoutAsync |

## Người chơi

| Mã | Yêu cầu | Nơi xử lý |
|---|---|---|
| YC-19 | Cửa hàng chỉ vật phẩm IsActive = true; tìm tên (chứa, không phân biệt hoa thường); lọc Type; Price tăng dần; trả ItemId, ItemName, Type, Price, Stock | Services/ShopService.cs GetShopItemsAsync |
| YC-20 | Mua: Quantity 1–99; vật phẩm tồn tại (404) và đang bán | DTOs/ShopDtos.cs, ShopService.BuyAsync |
| YC-21 | Mua: Stock và Gold đủ, không đủ thì báo lỗi và dữ liệu giữ nguyên | ShopService.BuyAsync |
| YC-22 | Mua: trừ Gold, trừ Stock, cộng kho (chưa có thì tạo, có thì cộng dồn), ghi Purchase – một transaction | ShopService.BuyAsync |
| YC-23 | Mua: trả Gold còn lại và Quantity hiện có của vật phẩm | DTOs/ShopDtos.cs BuyResponse |
| YC-24 | Kho đồ: ItemId, ItemName, Type, Quantity, sắp xếp theo ItemName | ShopService.GetInventoryAsync |
| YC-25 | Bán lại: Quantity > 0 và ≤ số đang có; mỗi cái 50% Price hiện tại, làm tròn xuống | ShopService.SellAsync |
| YC-26 | Bán lại: cộng Gold, cộng Stock, giảm kho, về 0 thì xóa dòng – một transaction; vật phẩm ngừng bán vẫn bán được | ShopService.SellAsync |
| YC-27 | Lịch sử mua của mình: ItemName, Quantity, UnitPrice, TotalPrice, CreatedAt, mới nhất trước | ShopService.GetPurchaseHistoryAsync |

## Admin

| Mã | Yêu cầu | Nơi xử lý |
|---|---|---|
| YC-28 | Xem mọi vật phẩm (kèm IsActive), tìm theo tên | Services/AdminService.cs GetItemsAsync |
| YC-29 | Thêm: ItemName bắt buộc ≤ 50, không trùng (không phân biệt hoa thường); Type hợp lệ; Price 1–100000; Stock ≥ 0; IsActive = true | DTOs/AdminDtos.cs, AdminService.CreateItemAsync |
| YC-30 | Cập nhật Price, Stock, IsActive (cùng ràng buộc); không sửa ItemName, Type; lịch sử giữ UnitPrice cũ | DTOs/AdminDtos.cs UpdateItemRequest, AdminService.UpdateItemAsync |
| YC-31 | Xóa chỉ khi chưa có lịch sử mua và không ai giữ, ngược lại 409 và giữ nguyên | AdminService.DeleteItemAsync |
| YC-32 | Danh sách người chơi: PlayerId, Username, DisplayName, Gold, IsLocked; tìm theo Username | AdminService.GetPlayersAsync |
| YC-33 | Khóa / mở khóa người chơi, không khóa được Admin (chỉ tìm trong Role = Player; Id của Admin → 400) | AdminService.SetLockAsync |
| YC-34 | Người bị khóa không gọi được API nào, kể cả đang đăng nhập | Program.cs OnTokenValidated |

## Ràng buộc, phân quyền, bảo mật

| Mã | Yêu cầu | Nơi xử lý |
|---|---|---|
| YC-35 | Chưa đăng nhập chỉ dùng được đăng ký, đăng nhập (401) | Program.cs FallbackPolicy, AuthController [AllowAnonymous] |
| YC-36 | Admin không mua / bán / có kho (403); Player không dùng API Admin (403) | [Authorize(Roles)] ở Shop/Inventory/Purchases/Admin*Controller |
| YC-37 | Kho đồ và lịch sử lấy theo người đang đăng nhập | AppControllerBase.CurrentPlayerId (từ token) |
| YC-38 | Gold, Stock, Quantity không bao giờ âm | ExecuteUpdate có điều kiện trong ShopService; Range trong DTO |
| YC-39 | Mật khẩu băm; không API trả mật khẩu / PasswordHash; trả DTO | AuthService (PasswordHasher), DTOs/ |
| YC-40 | Lỗi JSON {"message"} tiếng Việt có dấu, mã HTTP đúng, kể cả lỗi kiểm tra dữ liệu | Program.cs (InvalidModelStateResponseFactory, OnChallenge, OnForbidden, UseStatusCodePages, UseExceptionHandler) |
| YC-41 | JWT, phân quyền bằng Role | Program.cs AddJwtBearer, [Authorize(Roles)] |
| YC-42 | Token trong cookie HttpOnly, không trả trong body | AuthController.Login |
| YC-43 | Token mất hiệu lực ngay khi đăng xuất hoặc đổi mật khẩu | TokenVersion: AuthService + Program.cs OnTokenValidated |
| YC-44 | Swagger hiển thị đủ API | Program.cs AddSwaggerGen |
| YC-45 | Clone về chỉ sửa chuỗi kết nối là chạy; Jwt:Key mẫu ≥ 32 ký tự | appsettings.json, DbSeeder |

## Giả định

1. **Gold của người chơi có sẵn đồ:** đề yêu cầu mọi người chơi có 1000 Gold và có lịch sử mua khớp kho. Dữ liệu mẫu để Gold hiện tại là 1000 cho cả 5 người chơi (lịch sử mua khớp với kho, không suy ngược Gold), để kiểm được tình huống "người chơi có 1000 Gold".
2. **Admin:** Gold = 0, không có kho đồ. Cửa hàng (`/api/shop/items`) là chức năng của người chơi nên Admin gọi sẽ nhận 403; Admin xem vật phẩm qua `/api/admin/items`.
3. **Mã lỗi:** sai mật khẩu đăng nhập 401; tài khoản bị khóa khi đăng nhập 403; tài khoản bị khóa khi đang dùng token 401 (đề chấp nhận 401 hoặc 403); không đủ Gold / Stock, ngừng bán, khóa Admin 400; trùng tên 409; xóa vật phẩm đã được mua 409.
4. **Đổi mật khẩu:** thành công thì token đang dùng cũng bị thu hồi và cookie bị xóa – phải đăng nhập lại bằng mật khẩu mới.
5. **Khóa tài khoản:** ngoài việc chặn mọi API khi IsLocked = true, khóa còn thu hồi token hiện có (tăng TokenVersion), nên sau khi mở khóa người chơi phải đăng nhập lại.
6. **Kiểu cột trên MySQL:** `nvarchar(50)` dùng `varchar(50)` bộ mã utf8mb4 (lưu được tiếng Việt), `bit` dùng `tinyint(1)` – kiểu boolean của MySQL qua Pomelo; tên bảng, tên cột giữ đúng sơ đồ.
