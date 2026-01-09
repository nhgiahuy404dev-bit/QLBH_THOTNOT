using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using QLBH_THOTNOT.Models; // ViewModel (LoginViewModel, RegisterViewModel) phải được định nghĩa tại đây
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace QLBH_THOTNOT.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        // --- CẤU HÌNH EMAIL ---
        private const string SenderEmail = "ghuydth225653@gmail.com";
        private const string SenderPassword = "exrm oygq dlkz tyyt";

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ===================== 1. ĐĂNG NHẬP =====================
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid) return View(model);

            var taiKhoan = await _context.TaiKhoans
                .FirstOrDefaultAsync(t => t.TenDangNhap == model.TenDangNhap);

            if (taiKhoan == null || !BCrypt.Net.BCrypt.Verify(model.MatKhau, taiKhoan.MatKhauHash))
            {
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
                return View(model);
            }

            // **[LOGIC SỬA ĐỔI]** Chặn đăng nhập và CHUYỂN HƯỚNG
            if (!taiKhoan.IsActive)
            {
                // Xóa session/cookie hiện tại nếu có để đảm bảo họ bị chặn
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["Error"] = "Tài khoản của bạn đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.";
                // Chuyển hướng đến trang thông báo (AccessDenied)
                return RedirectToAction("AccessDenied");
            }

            // Tạo Claims để lưu thông tin đăng nhập
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, taiKhoan.Id),
                new Claim(ClaimTypes.Name, taiKhoan.HoTen ?? taiKhoan.TenDangNhap),
                new Claim(ClaimTypes.Email, taiKhoan.Email),
                new Claim(ClaimTypes.Role, taiKhoan.VaiTro)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = false,
                ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30),
                AllowRefresh = false
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProperties);

            // Lưu Session tiện dùng
            HttpContext.Session.SetString("TaiKhoanId", taiKhoan.Id);
            HttpContext.Session.SetString("VaiTro", taiKhoan.VaiTro);
            HttpContext.Session.SetString("UserName", taiKhoan.HoTen ?? taiKhoan.TenDangNhap);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        // ===================== 2. ĐĂNG KÝ =====================
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            // Kiểm tra trùng
            if (await _context.TaiKhoans.AnyAsync(t => t.TenDangNhap == model.TenDangNhap))
            {
                ModelState.AddModelError("TenDangNhap", "Tên đăng nhập đã tồn tại.");
                return View(model);
            }
            if (await _context.TaiKhoans.AnyAsync(t => t.Email == model.Email))
            {
                ModelState.AddModelError("Email", "Email đã được sử dụng.");
                return View(model);
            }

            // Xử lý quyền Admin (Logic: Đúng mã => Admin, Sai/Trống => Customer)
            string vaiTro = "Customer";
            if (!string.IsNullOrEmpty(model.MaAdmin) && model.MaAdmin.Trim() == "DTH225653")
            {
                vaiTro = "Admin";
            }

            try
            {
                var taiKhoan = new TaiKhoan
                {
                    Id = Guid.NewGuid().ToString(),
                    TenDangNhap = model.TenDangNhap,
                    Email = model.Email,
                    MatKhauHash = BCrypt.Net.BCrypt.HashPassword(model.MatKhau),
                    HoTen = model.HoTen,
                    DiaChi = model.DiaChi,
                    SoDienThoai = model.SoDienThoai,
                    VaiTro = vaiTro,
                    IsActive = true // Mặc định KÍCH HOẠT khi đăng ký
                };

                _context.TaiKhoans.Add(taiKhoan);
                await _context.SaveChangesAsync();

                TempData["Success"] = $"Đăng ký thành công! (Vai trò: {vaiTro}). Vui lòng đăng nhập.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                // Ghi chi tiết lỗi ra để người dùng thấy
                ModelState.AddModelError("", "Lỗi đăng ký: " + ex.Message + (ex.InnerException != null ? " | " + ex.InnerException.Message : ""));
                return View(model);
            }
        }

        // ===================== 3. QUÊN MẬT KHẨU (Gửi OTP) =====================
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            if (string.IsNullOrEmpty(email))
            {
                TempData["Error"] = "Vui lòng nhập email.";
                return View();
            }

            var user = await _context.TaiKhoans
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email.Trim().ToLower());

            if (user == null)
            {
                TempData["Error"] = "Email này chưa được đăng ký trong hệ thống.";
                return View();
            }

            // **[LOGIC SỬA ĐỔI]** Chặn tài khoản bị vô hiệu hóa gửi OTP và CHUYỂN HƯỚNG
            if (!user.IsActive)
            {
                TempData["Error"] = "Tài khoản của bạn đang bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.";
                return RedirectToAction("AccessDenied"); // Chuyển hướng thông báo
            }

            // Tạo OTP ngẫu nhiên
            string otp = new Random().Next(100000, 999999).ToString();

            // LƯU SESSION (Ghim tài khoản nào đang reset pass)
            HttpContext.Session.SetString("ResetOtp", otp);
            HttpContext.Session.SetString("ResetEmail", user.Email);
            HttpContext.Session.SetString("OtpTime", DateTime.Now.ToString());

            // Gửi Email
            try
            {
                string subject = "Mã xác thực Đặt lại mật khẩu - An Giang Food";
                string body = $@"
                    <div style='font-family:Arial; padding:20px; border:1px solid #ddd;'>
                        <h2 style='color:#d4af37'>An Giang Food</h2>
                        <p>Xin chào,</p>
                        <p>Mã OTP xác thực của bạn là:</p>
                        <h1 style='color:#d4af37; letter-spacing:5px;'>{otp}</h1>
                        <p>Mã có hiệu lực trong 5 phút.</p>
                    </div>";

                await SendEmailAsync(user.Email, subject, body);

                TempData["Success"] = "Mã OTP đã được gửi đến email của bạn.";
                return RedirectToAction("VerifyOtp");
            }
            catch (Exception)
            {
                TempData["Error"] = "Lỗi gửi mail: Không thể kết nối SMTP.";
                return View();
            }
        }

        // ===================== 4. XÁC THỰC OTP =====================
        [HttpGet]
        public IActionResult VerifyOtp()
        {
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("ResetEmail")))
            {
                return RedirectToAction("ForgotPassword");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult VerifyOtp(string otp1, string otp2, string otp3, string otp4, string otp5, string otp6)
        {
            string inputOtp = $"{otp1}{otp2}{otp3}{otp4}{otp5}{otp6}";
            string? sessionOtp = HttpContext.Session.GetString("ResetOtp");
            string? sessionTime = HttpContext.Session.GetString("OtpTime");

            if (string.IsNullOrEmpty(sessionOtp) || string.IsNullOrEmpty(sessionTime))
            {
                TempData["Error"] = "Phiên hết hạn. Vui lòng thực hiện lại.";
                return RedirectToAction("ForgotPassword");
            }

            // Kiểm tra thời gian (5 phút)
            if (DateTime.Now.Subtract(DateTime.Parse(sessionTime)).TotalMinutes > 5)
            {
                HttpContext.Session.Clear();
                TempData["Error"] = "Mã OTP đã hết hạn.";
                return RedirectToAction("ForgotPassword");
            }

            if (inputOtp == sessionOtp)
            {
                return RedirectToAction("ResetPassword");
            }
            else
            {
                TempData["Error"] = "Mã OTP không chính xác.";
                return View();
            }
        }

        // ===================== 5. ĐẶT LẠI MẬT KHẨU =====================
        [HttpGet]
        public IActionResult ResetPassword()
        {
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("ResetEmail")))
                return RedirectToAction("Login");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string newPassword, string confirmPassword)
        {
            string? email = HttpContext.Session.GetString("ResetEmail");

            if (string.IsNullOrEmpty(email)) return RedirectToAction("Login");

            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "Mật khẩu xác nhận không khớp.";
                return View();
            }

            var user = await _context.TaiKhoans.FirstOrDefaultAsync(u => u.Email == email);
            if (user != null)
            {
                user.MatKhauHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
                await _context.SaveChangesAsync();

                HttpContext.Session.Clear();

                TempData["Success"] = "Đổi mật khẩu thành công. Hãy đăng nhập lại!";
                return RedirectToAction("Login");
            }

            TempData["Error"] = "Lỗi: Không tìm thấy tài khoản.";
            return View();
        }

        // ===================== 6. CÁC HÀM KHÁC =====================

        // Đăng xuất
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }

        // Trang từ chối truy cập (Được dùng làm trang thông báo tài khoản bị khóa)
        public IActionResult AccessDenied()
        {
            return View();
        }

        // Helper: Gửi Email qua SMTP
        private async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            var client = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(SenderEmail, SenderPassword)
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(SenderEmail, "An Giang Food Support"),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            mailMessage.To.Add(toEmail);

            await client.SendMailAsync(mailMessage);
        }

        // --- VIEW MODELS (ĐÃ XÓA VÀ CHUYỂN SANG QLBH_THOTNOT.Models) ---
    }
}