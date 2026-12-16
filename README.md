# Cửa hàng vật phẩm – GAM106 (Đề thi Buổi 1)

Back-End Web API cho cửa hàng vật phẩm của game online: **ASP.NET Core Web API (C#, .NET 10) + Entity Framework Core + MySQL (Pomelo)**, CSDL tạo bằng **Migration**, xác thực **JWT trong cookie HttpOnly**, phân quyền **Admin / Player** bằng `[Authorize(Roles = ...)]`.

## Chạy

Cần .NET 10 SDK và MySQL 8.

1. Mở `appsettings.json`, sửa **chuỗi kết nối** cho đúng MySQL của máy (mặc định `User=root;Password=123456`):
   ```json
   "DefaultConnection": "Server=localhost;Port=3306;Database=gam106_item_shop;User=root;Password=123456;"
   ```
2. Chạy:
   ```bash
   dotnet run
   ```
3. Mở Swagger: **http://localhost:5080/swagger**

Khi khởi động, ứng dụng **tự Migrate** (tạo database và bảng) và **tự tạo dữ liệu mẫu** nếu bảng `Player` còn trống. Không cần biến môi trường, User Secrets hay lệnh nào khác. `appsettings.json` có sẵn `Jwt:Key` mẫu (63 ký tự).

## Tài khoản mẫu (mật khẩu mặc định `Abc@123`)

| Username | Vai trò | Gold | Kho đồ có sẵn |
|---|---|---|---|
| admin | Admin | 0 | – |
| player01 | Player | 1000 | Kiếm Gỗ × 2, Bình Máu Nhỏ × 5 |
| player02 | Player | 1000 | Giáp Da × 2, Kiếm Gỗ × 1 |
| player03, player04, player05 | Player | 1000 | trống |

Lịch sử mua của player01 và player02 khớp với kho đồ.

| Vật phẩm | Type | Price | Stock | IsActive |
|---|---|---|---|---|
| Kiếm Gỗ | Weapon | 200 | 47 | true |
| Kiếm Sắt | Weapon | 400 | 20 | true |
| Cung Cổ | Weapon | 300 | 10 | **false** (ngừng bán) |
| Giáp Da | Armor | 151 | 28 | true |
| Giáp Sắt | Armor | 600 | 2 | true |
| Khiên Rồng | Armor | 900 | **0** (hết hàng) | true |
| Bình Máu Nhỏ | Potion | 50 | 95 | true |
| Bình Mana | Potion | 80 | 100 | true |

## Thử trên Swagger

1. `POST /api/auth/login` → **Try it out**: body mẫu đã điền sẵn `player01 / Abc@123` → **Execute**. Response **không có token**; token JWT được ghi vào cookie **HttpOnly** `access_token`, Swagger (cùng trình duyệt) tự gửi kèm ở các request sau.
2. Gọi các API khác (mọi body đều có giá trị mẫu). Muốn đổi tài khoản: `POST /api/auth/logout` rồi đăng nhập tài khoản khác. Muốn mở cùng lúc Player và Admin: một cửa sổ thường, một cửa sổ ẩn danh.

| Tình huống | Cách thử | Kết quả |
|---|---|---|
| Không đủ Gold | player03 mua `{"itemId": 2, "quantity": 3}` (Kiếm Sắt 400) | 400, Gold vẫn 1000 |
| Không đủ hàng / ngừng bán | mua `{"itemId": 5, "quantity": 5}` (Giáp Sắt còn 2) / `{"itemId": 3, "quantity": 1}` (Cung Cổ) | 400, dữ liệu giữ nguyên |
| Mua cộng dồn | mua Bình Mana 2 rồi 3 | kho 1 dòng Quantity 5, lịch sử 2 dòng |
| Bán lại làm tròn xuống | player02 bán `{"itemId": 4, "quantity": 2}` (Giáp Da 151) | Gold +150, Stock +2, dòng kho bị xóa |
| Đổi giá không đổi lịch sử | Admin `PUT /api/admin/items/1` giá 300 | lịch sử Kiếm Gỗ vẫn UnitPrice 200 |
| Xóa vật phẩm đã bán | Admin `DELETE /api/admin/items/1` | 409, vật phẩm còn nguyên |
| Sai vai trò / chưa đăng nhập | Admin mua; Player thêm vật phẩm; chưa đăng nhập xem cửa hàng | 403 / 403 / 401 |
| Khóa khi đang đăng nhập | Admin `PUT /api/admin/players/{id}/lock`, người đó gọi API | 401 "Tài khoản đã bị khóa" |
| Token cũ sau đăng xuất / đổi mật khẩu | gửi lại cookie cũ: `curl.exe -i http://localhost:5080/api/auth/me -H "Cookie: access_token=TOKEN_CU"` | 401 |

## Danh sách API

| Method | Đường dẫn | Quyền | Chức năng |
|---|---|---|---|
| POST | `/api/auth/register` | Công khai | Đăng ký (Role = Player, Gold = 1000) |
| POST | `/api/auth/login` | Công khai | Đăng nhập, token vào cookie HttpOnly |
| GET | `/api/auth/me` | Đã đăng nhập | Username, DisplayName, Gold, Role, tổng Quantity trong kho |
| PUT | `/api/auth/change-password` | Đã đăng nhập | Đổi mật khẩu (token cũ mất hiệu lực, cần đăng nhập lại) |
| POST | `/api/auth/logout` | Đã đăng nhập | Đăng xuất (token cũ mất hiệu lực) |
| GET | `/api/shop/items?name=&type=` | Player | Cửa hàng: vật phẩm đang bán, tìm theo tên, lọc Type, Price tăng dần |
| POST | `/api/shop/buy` | Player | Mua `{itemId, quantity}` (1–99) |
| GET | `/api/inventory` | Player | Kho đồ, sắp xếp theo ItemName |
| POST | `/api/inventory/sell` | Player | Bán lại `{itemId, quantity}`, mỗi cái nhận 50% Price (làm tròn xuống) |
| GET | `/api/purchases` | Player | Lịch sử mua của mình, mới nhất trước |
| GET | `/api/admin/items?name=` | Admin | Mọi vật phẩm (kể cả ngừng bán) |
| POST | `/api/admin/items` | Admin | Thêm vật phẩm |
| PUT | `/api/admin/items/{id}` | Admin | Sửa Price, Stock, IsActive |
| DELETE | `/api/admin/items/{id}` | Admin | Xóa (chỉ khi chưa có lịch sử mua và không ai đang giữ) |
| GET | `/api/admin/players?username=` | Admin | Danh sách người chơi |
| PUT | `/api/admin/players/{id}/lock` | Admin | Khóa tài khoản người chơi |
| PUT | `/api/admin/players/{id}/unlock` | Admin | Mở khóa tài khoản người chơi |

Mọi lỗi trả JSON `{"message": "..."}` tiếng Việt có dấu với mã 400 / 401 / 403 / 404 / 409, kể cả lỗi kiểm tra dữ liệu đầu vào và lỗi sai định dạng JSON.

## Ghi chú thiết kế

- **CSDL đúng sơ đồ:** 4 bảng `Player`, `Item`, `Inventory` (khóa chính ghép `PlayerId, ItemId`), `Purchase`. Cột duy nhất thêm ngoài sơ đồ là **`Player.TokenVersion`**, chỉ phục vụ thu hồi token (mức 4).
- **Thu hồi token:** token mang `TokenVersion`. Mỗi request, `OnTokenValidated` (Program.cs) đọc lại CSDL: tài khoản bị khóa → 401 "Tài khoản đã bị khóa"; token có version cũ → 401. Đăng xuất, đổi mật khẩu và bị khóa đều tăng `TokenVersion` nên token cũ hết dùng được ngay, kể cả khi gửi lại thủ công.
- **Swagger:** mỗi API có mô tả tiếng Việt và body mẫu điền sẵn (lấy từ chú thích `///` qua file XML sinh lúc build).
- **Transaction:** mua và bán lại chạy trong một transaction; các câu trừ Gold / Stock / Quantity có điều kiện (`>=`) nên không bao giờ âm.
- **Phân quyền:** `[Authorize(Roles = "Player")]` / `[Authorize(Roles = "Admin")]` ở mức controller; mọi API khác mặc định phải đăng nhập (FallbackPolicy), chỉ đăng ký và đăng nhập là `[AllowAnonymous]`.
- **Mật khẩu:** băm bằng `PasswordHasher` của ASP.NET Core Identity; không API nào trả mật khẩu hay PasswordHash; mọi response là DTO.
