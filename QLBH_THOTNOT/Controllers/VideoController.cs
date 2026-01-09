using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QLBH_THOTNOT.Data;
using QLBH_THOTNOT.Models;
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
// Cần thêm thư viện này nếu bạn dùng hàm ProcessYouTubeUrl trên
// using System.Web; 

namespace QLBH_THOTNOT.Controllers
{
    [Authorize(Roles = "Admin")] // Bảo mật: Chỉ Admin mới quản lý được
    public class VideoController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VideoController(ApplicationDbContext context)
        {
            _context = context;
        }

        // 1. QUẢN LÝ VIDEO (Index)
        public async Task<IActionResult> Index()
        {
            var videos = await _context.Videos.OrderByDescending(v => v.Id).ToListAsync();
            return View(videos);
        }

        // 2. GET: Create
        public IActionResult Create()
        {
            return View();
        }

        // 3. POST: Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TieuDe, UrlYouTube, MoTa, TaiKhoanId")] Video video)
        {
            // Lấy ID người dùng hiện tại (Admin)
            video.TaiKhoanId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            // QUAN TRỌNG: Xử lý URL trước khi lưu
            video.UrlYouTube = ProcessYouTubeUrl(video.UrlYouTube);

            if (ModelState.IsValid)
            {
                _context.Add(video);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Thêm video mới thành công!";
                return RedirectToAction(nameof(Index));
            }
            return View(video);
        }

        // 4. GET: Edit
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var video = await _context.Videos.FindAsync(id);
            if (video == null) return NotFound();
            return View(video);
        }

        // 5. POST: Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id, TieuDe, UrlYouTube, MoTa, TaiKhoanId")] Video video)
        {
            if (id != video.Id) return NotFound();

            // QUAN TRỌNG: Xử lý URL trước khi lưu
            video.UrlYouTube = ProcessYouTubeUrl(video.UrlYouTube);

            if (ModelState.IsValid)
            {
                _context.Update(video);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Cập nhật video thành công!";
                return RedirectToAction(nameof(Index));
            }
            return View(video);
        }

        // 6. DELETE:
        public async Task<IActionResult> Delete(int id)
        {
            var video = await _context.Videos.FindAsync(id);
            if (video != null)
            {
                _context.Videos.Remove(video);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã xóa video.";
            }
            return RedirectToAction(nameof(Index));
        }

        // Helper chuyển đổi (Dùng Logic đơn giản)
        private string ProcessYouTubeUrl(string inputUrl)
        {
            if (inputUrl.Contains("/embed/")) return inputUrl;

            // Xử lý các định dạng phổ biến: watch?v=ID hoặc youtu.be/ID
            if (inputUrl.Contains("watch?v="))
            {
                // Lấy ID sau watch?v=
                var match = System.Text.RegularExpressions.Regex.Match(inputUrl, @"v=([^&]+)");
                if (match.Success)
                    return $"https://www.youtube.com/embed/{match.Groups[1].Value}";
            }
            else if (inputUrl.Contains("youtu.be/"))
            {
                // Lấy ID sau youtu.be/
                var match = System.Text.RegularExpressions.Regex.Match(inputUrl, @"youtu\.be\/([^?&]+)");
                if (match.Success)
                    return $"https://www.youtube.com/embed/{match.Groups[1].Value}";
            }

            return inputUrl; // Trả về link gốc nếu không phân tích được
        }
        // Đặt code này vào cuối class VideoController trong Controller của bạn.

        // 7. RẠP CHIẾU PHIM (PUBLIC VIEW)
        [AllowAnonymous]
        public async Task<IActionResult> Theater(int? id)
        {
            // Lấy toàn bộ video
            var videos = await _context.Videos.OrderByDescending(v => v.Id).ToListAsync();

            if (!videos.Any())
            {
                return View("Index", new List<Video>()); // Trả về trang list trống nếu không có video
            }

            // Nếu không có ID, chọn video mới nhất làm video chính
            var currentVideo = videos.FirstOrDefault(v => v.Id == id) ?? videos.First();

            // Truyền cả danh sách và video đang xem sang View
            ViewBag.Playlist = videos;
            ViewBag.CurrentVideo = currentVideo;

            return View();
        }
    }
}