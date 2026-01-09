using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;

var builder = WebApplication.CreateBuilder(args);
// 1. Thêm dịch vụ Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(5); // OTP hết hạn sau 5 phút
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
// Add services
builder.Services.AddControllersWithViews();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// DUY NHẤT 1 LẦN ĐĂNG KÝ DbContext + có log
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")!)
           .EnableSensitiveDataLogging()
           .LogTo(Console.WriteLine, LogLevel.Information));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";

        // TẮT TRÌNH DUYỆT = MẤT ĐĂNG NHẬP NGAY (đây là cái bạn cần!)
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);   // sống tối đa 30 phút
        options.SlidingExpiration = false;                   // không gia hạn khi dùng

        // QUAN TRỌNG NHẤT: Không lưu cookie vĩnh viễn → tắt browser là logout
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = SameSiteMode.Strict;

        // DÒNG DUY NHẤT CẦN THÊM ĐỂ TẮT "NHỚ ĐĂNG NHẬP"
        options.Cookie.IsEssential = true;
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// Pipeline
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage(); // <<< Quan trọng: thấy lỗi ngay
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseSession();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();