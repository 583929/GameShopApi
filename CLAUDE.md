# Luật làm bài – Cửa hàng vật phẩm (GAM106 – Đề thi Buổi 1)
Đọc file này và YEU_CAU.md trước khi làm bất cứ việc gì.

## Nguồn chuẩn
- YEU_CAU.md (chép từ đề) là nguồn duy nhất. Không thêm, bớt, đổi yêu cầu.
- Chỗ chưa rõ: ghi vào mục "Giả định" trong YEU_CAU.md, chọn cách an toàn.

## Công nghệ (bắt buộc)
- ASP.NET Core Web API, C#, .NET 10. EF Core 9 + Pomelo 9 (cùng 9.x).
- CSDL tạo bằng Migration. CẤM InMemory, SQLite, EnsureCreated, Python, Node.js.
- Tên bảng, cột đúng sơ đồ: Player, Item, Inventory, Purchase. Chỉ thêm Player.TokenVersion (thu hồi token).

## Kiến trúc
- Controller chỉ nhận request, gọi một Service, trả kết quả.
- Service chứa nghiệp vụ. Mua / bán lại dùng transaction.
- Mọi request/response dùng DTO. Không trả entity.

## Lỗi
- Luôn trả JSON {"message": "..."} tiếng Việt có dấu.
- 400 dữ liệu sai, 401 chưa đăng nhập/token hỏng, 403 không đủ quyền, 404 không tìm thấy, 409 xung đột.

## Bảo mật
- Băm mật khẩu. Không DTO nào có PasswordHash hoặc mật khẩu.
- Mọi API yêu cầu đăng nhập (FallbackPolicy), chỉ mở đăng ký và đăng nhập.
- Phân quyền Admin/Player bằng [Authorize(Roles)], không kiểm quyền người gọi bằng if trong service.
- Token trong cookie HttpOnly, không trả trong body. Đăng xuất / đổi mật khẩu / bị khóa: token cũ hết dùng được.

## Chạy được trên máy khác
- appsettings.json có ConnectionStrings mẫu và Jwt:Key mẫu (>= 32 ký tự).
- Khởi động tự Migrate và tự tạo dữ liệu mẫu nếu bảng trống.

## Repo
- Không commit bin/, obj/, .vs/, file .db, script thử, báo cáo, ảnh, đề thi.
