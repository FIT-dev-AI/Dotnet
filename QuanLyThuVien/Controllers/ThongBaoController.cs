using Microsoft.AspNetCore.Mvc;
using QuanLyThuVien.Models;
using QuanLyThuVien.Services;
using QuanLyThuVien.Data;
using Microsoft.EntityFrameworkCore;

namespace QuanLyThuVien.Controllers
{
    public class ThongBaoController : Controller
    {
        private readonly IThongBaoService _thongBaoService;
        private readonly ApplicationDbContext _db;

        public ThongBaoController(IThongBaoService thongBaoService, ApplicationDbContext db)
        {
            _thongBaoService = thongBaoService;
            _db = db;
        }

        // GET: Danh sách thông báo cho độc giả
        public async Task<IActionResult> Index()
        {
            try
            {
                // Lấy ID độc giả từ session/login
                var docGiaId = GetCurrentDocGiaId();
                if (docGiaId == 0)
                {
                    TempData["error"] = "Vui lòng đăng nhập để xem thông báo!";
                    return RedirectToAction("Index", "Login");
                }

                var thongBaos = await _thongBaoService.GetThongBaoByDocGiaAsync(docGiaId);
                ViewBag.SoThongBaoChuaDoc = await _thongBaoService.GetSoThongBaoChuaDocAsync(docGiaId);
                
                return View(thongBaos);
            }
            catch (Exception ex)
            {
                TempData["error"] = "Lỗi khi tải thông báo: " + ex.Message;
                return View(new List<ThongBao>());
            }
        }

        // POST: Đánh dấu đã đọc
        [HttpPost]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            try
            {
                var result = await _thongBaoService.MarkAsReadAsync(id);
                if (result)
                {
                    return Json(new { success = true, message = "Đã đánh dấu đọc" });
                }
                return Json(new { success = false, message = "Không thể đánh dấu đọc" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi: " + ex.Message });
            }
        }

        // POST: Xóa thông báo
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var result = await _thongBaoService.DeleteThongBaoAsync(id);
                if (result)
                {
                    TempData["success"] = "Đã xóa thông báo";
                }
                else
                {
                    TempData["error"] = "Không thể xóa thông báo";
                }
            }
            catch (Exception ex)
            {
                TempData["error"] = "Lỗi khi xóa thông báo: " + ex.Message;
            }
            
            return RedirectToAction("Index");
        }

        // GET: Chi tiết thông báo
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var thongBao = await _db.ThongBaos
                    .Include(tb => tb.PhieuMuon)
                    .ThenInclude(pm => pm.CTPhieuMuon)
                    .ThenInclude(ct => ct.Sach)
                    .Include(tb => tb.Sach)
                    .ThenInclude(s => s.TacGia)
                    .Include(tb => tb.Sach)
                    .ThenInclude(s => s.TheLoai)
                    .FirstOrDefaultAsync(tb => tb.ID_ThongBao == id);

                if (thongBao == null)
                {
                    TempData["error"] = "Không tìm thấy thông báo";
                    return RedirectToAction("Index");
                }

                // Đánh dấu đã đọc khi xem chi tiết
                if (!thongBao.DaDoc)
                {
                    await _thongBaoService.MarkAsReadAsync(id);
                }

                return View(thongBao);
            }
            catch (Exception ex)
            {
                TempData["error"] = "Lỗi khi tải chi tiết thông báo: " + ex.Message;
                return RedirectToAction("Index");
            }
        }

        // API: Lấy số thông báo chưa đọc (dùng cho badge)
        [HttpGet]
        public async Task<IActionResult> GetUnreadCount()
        {
            try
            {
                var docGiaId = GetCurrentDocGiaId();
                if (docGiaId == 0)
                {
                    return Json(new { count = 0 });
                }

                var count = await _thongBaoService.GetSoThongBaoChuaDocAsync(docGiaId);
                return Json(new { count = count });
            }
            catch (Exception ex)
            {
                return Json(new { count = 0, error = ex.Message });
            }
        }

        // API: Lấy thông báo mới nhất (dùng cho notification dropdown)
        [HttpGet]
        public async Task<IActionResult> GetLatestNotifications()
        {
            try
            {
                var docGiaId = GetCurrentDocGiaId();
                if (docGiaId == 0)
                {
                    return Json(new { notifications = new List<object>() });
                }

                var thongBaos = await _db.ThongBaos
                    .Where(tb => tb.ID_DocGia == docGiaId)
                    .OrderByDescending(tb => tb.NgayTao)
                    .Take(5)
                    .Select(tb => new
                    {
                        id = tb.ID_ThongBao,
                        tieuDe = tb.TieuDe,
                        noiDung = tb.NoiDung.Length > 100 ? tb.NoiDung.Substring(0, 100) + "..." : tb.NoiDung,
                        ngayTao = tb.NgayTao.ToString("dd/MM/yyyy HH:mm"),
                        daDoc = tb.DaDoc,
                        loaiThongBao = tb.LoaiThongBao,
                        mucDo = tb.MucDo
                    })
                    .ToListAsync();

                return Json(new { notifications = thongBaos });
            }
            catch (Exception ex)
            {
                return Json(new { notifications = new List<object>(), error = ex.Message });
            }
        }

        // Helper method để lấy ID độc giả hiện tại
        private int GetCurrentDocGiaId()
        {
            try
            {
                // Lấy từ LoginController.id và tìm độc giả tương ứng
                var taiKhoanId = LoginController.id;
                if (taiKhoanId > 0)
                {
                    var docGia = _db.DocGias.FirstOrDefault(dg => dg.ID_TaiKhoan == taiKhoanId);
                    return docGia?.ID_DocGia ?? 0;
                }
                return 0;
            }
            catch
            {
                return 0;
            }
        }
    }
} 