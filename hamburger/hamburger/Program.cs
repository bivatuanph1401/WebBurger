using Microsoft.EntityFrameworkCore;
using hamburger.Data;

var builder = WebApplication.CreateBuilder(args);

// 1. ĐĂNG KÝ KẾT NỐI SQL
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. ĐĂNG KÝ CONTROLLERS VỚI VIEWS
builder.Services.AddControllersWithViews();

// Thêm dòng này vào
builder.Services.AddHttpContextAccessor();

builder.Services.AddHttpClient();

// 3. CẤU HÌNH COOKIE AUTHENTICATION (Để [Authorize] hoạt động)
builder.Services.AddAuthentication("CookieAuth")
    .AddCookie("CookieAuth", config =>
    {
        config.Cookie.Name = "User.Cookie";
        config.Cookie.HttpOnly = true;
        config.LoginPath = "/Account/Login";
        config.AccessDeniedPath = "/Account/AccessDenied";
        config.ExpireTimeSpan = TimeSpan.FromMinutes(60);
    });

// 4. CẤU HÌNH SESSION
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

// --- CẤU HÌNH PIPELINE (THỨ TỰ LÀ SỐNG CÒN) ---

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles(); // Load CSS/JS
app.UseRouting();

// Chạy Session TRƯỚC Authentication
app.UseSession();

// Xác thực danh tính TRƯỚC khi kiểm tra quyền
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();