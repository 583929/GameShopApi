using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using GameShopApi.Data;
using GameShopApi.DTOs;
using GameShopApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

const string AccountLockedItemKey = "AccountLocked";

var builder = WebApplication.CreateBuilder(args);

// ---------- CSDL: MySQL qua EF Core (Pomelo) ----------
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Thiếu ConnectionStrings:DefaultConnection trong appsettings.json.");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 0))));

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ShopService>();
builder.Services.AddScoped<AdminService>();

// ---------- Controller + lỗi kiểm tra dữ liệu dạng {"message": "..."} tiếng Việt ----------
builder.Services.AddControllers(options =>
    {
        // Không tự thêm [Required] tiếng Anh cho thuộc tính string không-null.
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

        var messages = options.ModelBindingMessageProvider;
        messages.SetMissingRequestBodyRequiredValueAccessor(() => "Thiếu dữ liệu gửi lên (body JSON).");
        messages.SetMissingBindRequiredValueAccessor(field => $"Thiếu giá trị cho {field}.");
        messages.SetMissingKeyOrValueAccessor(() => "Thiếu khóa hoặc giá trị.");
        messages.SetValueMustNotBeNullAccessor(field => $"{field} không được để trống.");
        messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"Giá trị '{value}' không hợp lệ cho {field}.");
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Giá trị '{value}' không hợp lệ.");
        messages.SetUnknownValueIsInvalidAccessor(field => $"Giá trị của {field} không hợp lệ.");
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Giá trị không hợp lệ.");
        messages.SetValueIsInvalidAccessor(value => $"Giá trị '{value}' không hợp lệ.");
        messages.SetValueMustBeANumberAccessor(field => $"{field} phải là số.");
        messages.SetNonPropertyValueMustBeANumberAccessor(() => "Giá trị phải là số.");
    })
    .AddJsonOptions(options =>
    {
        // Lỗi đọc JSON (sai kiểu, sai cú pháp) không lộ câu tiếng Anh của System.Text.Json.
        options.AllowInputFormatterExceptionMessages = false;
        // Giữ nguyên chữ tiếng Việt có dấu trong JSON (không đổi thành \uXXXX).
        options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
    });

// JSON ghi trực tiếp bằng WriteAsJsonAsync (lỗi 401/403/404/500) cũng giữ chữ có dấu.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping);

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    // 404/415… của framework không trả ProblemDetails tiếng Anh; UseStatusCodePages bên dưới ghi {"message"}.
    options.SuppressMapClientErrors = true;

    options.InvalidModelStateResponseFactory = context =>
    {
        var message = context.ModelState.Values
            .SelectMany(entry => entry.Errors)
            .Where(error => error.Exception is null && !string.IsNullOrWhiteSpace(error.ErrorMessage))
            .Select(error => error.ErrorMessage)
            .FirstOrDefault()
            ?? "Dữ liệu gửi lên không hợp lệ hoặc sai định dạng JSON.";

        return new BadRequestObjectResult(new MessageResponse(message));
    };
});

// ---------- JWT trong cookie HttpOnly + thu hồi token ----------
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Jwt:Key trong appsettings.json phải có từ 32 ký tự.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            // Token nằm trong cookie HttpOnly, không nằm trong body hay header do client tự gắn.
            OnMessageReceived = context =>
            {
                context.Token = context.Request.Cookies[AuthService.CookieName];
                return Task.CompletedTask;
            },

            // Mỗi request đọc lại CSDL: tài khoản còn tồn tại, chưa bị khóa, TokenVersion trong token còn khớp.
            // Đăng xuất / đổi mật khẩu tăng TokenVersion → token cũ bị từ chối (401) dù còn hạn.
            OnTokenValidated = async context =>
            {
                var idText = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var versionText = context.Principal?.FindFirst(AuthService.TokenVersionClaim)?.Value;
                if (!int.TryParse(idText, out var playerId) || !int.TryParse(versionText, out var tokenVersion))
                {
                    context.Fail("Token không hợp lệ.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var account = await db.Players.AsNoTracking()
                    .Where(player => player.PlayerId == playerId)
                    .Select(player => new { player.IsLocked, player.TokenVersion })
                    .FirstOrDefaultAsync();

                if (account is null)
                {
                    context.Fail("Tài khoản không tồn tại.");
                    return;
                }

                // Kiểm khóa trước để người bị khóa nhận đúng câu "Tài khoản đã bị khóa".
                if (account.IsLocked)
                {
                    context.HttpContext.Items[AccountLockedItemKey] = true;
                    context.Fail(AuthService.AccountLockedMessage);
                    return;
                }

                if (account.TokenVersion != tokenVersion)
                    context.Fail("Token đã bị thu hồi.");
            },

            // 401: chưa đăng nhập, token sai / hết hạn / đã thu hồi, hoặc tài khoản bị khóa.
            OnChallenge = async context =>
            {
                context.HandleResponse();
                var isLocked = context.HttpContext.Items.ContainsKey(AccountLockedItemKey);
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new MessageResponse(isLocked
                    ? AuthService.AccountLockedMessage
                    : "Bạn chưa đăng nhập hoặc phiên đăng nhập đã hết hạn."));
            },

            // 403: đã đăng nhập nhưng sai vai trò (Admin gọi API mua, Player gọi API quản trị).
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new MessageResponse("Bạn không có quyền thực hiện chức năng này."));
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    // Mặc định mọi API đều phải đăng nhập; chỉ đăng ký và đăng nhập có [AllowAnonymous].
    options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

// ---------- Swagger ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Cửa hàng vật phẩm – GAM106",
        Version = "v1",
        Description = "Gọi POST /api/auth/login trước. Token JWT nằm trong cookie HttpOnly nên Swagger tự gửi kèm ở các request sau. " +
                      "Tài khoản mẫu: admin / Abc@123 (Admin), player01 … player05 / Abc@123 (Player)."
    });

    // Mô tả tiếng Việt và giá trị mẫu (đã điền sẵn khi bấm Try it out) lấy từ chú thích /// trong code.
    var xmlPath = Path.Combine(AppContext.BaseDirectory, "GameShopApi.xml");
    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
});

var app = builder.Build();

// Tự Migrate và tự tạo dữ liệu mẫu khi khởi động.
await DbSeeder.MigrateAndSeedAsync(app.Services);

app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new MessageResponse("Lỗi hệ thống, vui lòng thử lại sau."));
}));

// Mọi phản hồi lỗi không có nội dung (404 sai đường dẫn, 405, 415…) đều thành {"message": "..."}.
app.UseStatusCodePages(async statusContext =>
{
    var response = statusContext.HttpContext.Response;
    var message = response.StatusCode switch
    {
        StatusCodes.Status400BadRequest => "Yêu cầu không hợp lệ.",
        StatusCodes.Status401Unauthorized => "Bạn chưa đăng nhập hoặc phiên đăng nhập đã hết hạn.",
        StatusCodes.Status403Forbidden => "Bạn không có quyền thực hiện chức năng này.",
        StatusCodes.Status404NotFound => "Không tìm thấy đường dẫn API.",
        StatusCodes.Status405MethodNotAllowed => "Phương thức HTTP không được hỗ trợ cho đường dẫn này.",
        StatusCodes.Status415UnsupportedMediaType => "Kiểu dữ liệu không được hỗ trợ, hãy gửi JSON (application/json).",
        _ => "Đã xảy ra lỗi khi xử lý yêu cầu."
    };
    await response.WriteAsJsonAsync(new MessageResponse(message));
});

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
