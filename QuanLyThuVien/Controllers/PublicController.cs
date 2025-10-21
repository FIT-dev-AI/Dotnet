using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyThuVien.Data;
using QuanLyThuVien.Models;

namespace QuanLyThuVien.Controllers
{
    public class PublicController : Controller
    {
        private readonly ApplicationDbContext _db;

        public PublicController(ApplicationDbContext db)
        {
            _db = db;
        }

        // GET: Public/Sach/5
        [HttpGet]
        public async Task<IActionResult> Sach(int id)
        {
            try
            {
                var sach = await _db.Saches
                    .Include(s => s.TacGia)
                    .Include(s => s.TheLoai)
                    .FirstOrDefaultAsync(s => s.ID_Sach == id);

                if (sach == null)
                {
                    ViewBag.ErrorMessage = "Không tìm thấy thông tin sách này.";
                    return View("Error");
                }

                // Kiểm tra số lượng sách còn lại
                ViewBag.CoTheMuon = sach.SoLuong > 0;
                ViewBag.SoLuongConLai = sach.SoLuong;

                return View(sach);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Có lỗi xảy ra khi tải thông tin sách.";
                return View("Error");
            }
        }

        // POST: Public/TaoYeuCauMuon
        [HttpPost]
        public async Task<IActionResult> TaoYeuCauMuon([FromBody] TaoYeuCauMuonRequest request)
        {
            try
            {
                // Validate input
                if (request == null || request.ID_Sach <= 0 || string.IsNullOrEmpty(request.Email))
                {
                    return Json(new { success = false, message = "Thông tin không hợp lệ." });
                }

                // Kiểm tra sách tồn tại
                var sach = await _db.Saches.FindAsync(request.ID_Sach);
                if (sach == null)
                {
                    return Json(new { success = false, message = "Sách không tồn tại." });
                }

                // Kiểm tra số lượng
                if (sach.SoLuong <= 0)
                {
                    return Json(new { success = false, message = "Sách hiện tại đã hết. Vui lòng thử lại sau." });
                }

                // Tìm độc giả theo email
                var docGia = await _db.DocGias.FirstOrDefaultAsync(d => d.Email == request.Email);
                if (docGia == null)
                {
                    return Json(new { 
                        success = false, 
                        message = "Email không tồn tại trong hệ thống. Vui lòng liên hệ thư viện để được hỗ trợ đăng ký." 
                    });
                }

                // Kiểm tra số lượng yêu cầu đang chờ của độc giả
                var yeuCauDangCho = await _db.YeuCauMuonSaches
                    .CountAsync(y => y.ID_DocGia == docGia.ID_DocGia && 
                                     y.TrangThai == TrangThaiYeuCauMuon.ChoDuyet);

                if (yeuCauDangCho >= CauHinhYeuCauMuon.SoLuongYeuCauToiDa)
                {
                    return Json(new { 
                        success = false, 
                        message = $"Bạn đã có {yeuCauDangCho} yêu cầu đang chờ duyệt. Không thể tạo thêm yêu cầu mới." 
                    });
                }

                // Tạo yêu cầu mượn sách
                var yeuCau = new YeuCauMuonSach
                {
                    ID_DocGia = docGia.ID_DocGia,
                    ID_Sach = request.ID_Sach,
                    SoLuongMuon = Math.Min(request.SoLuongMuon, CauHinhYeuCauMuon.SoLuongMuonToiDa),
                    NgayTaoYeuCau = DateTime.Now,
                    NgayMuonMongMuon = request.NgayMuonMongMuon ?? DateTime.Now.AddDays(1),
                    NgayTraDuKien = request.NgayTraDuKien ?? DateTime.Now.AddDays(CauHinhYeuCauMuon.SoNgayMuonMacDinh),
                    LyDoMuon = request.LyDoMuon ?? "Yêu cầu qua QR Code",
                    TrangThai = TrangThaiYeuCauMuon.ChoDuyet
                };

                await _db.YeuCauMuonSaches.AddAsync(yeuCau);
                await _db.SaveChangesAsync();

                return Json(new { 
                    success = true, 
                    message = "Yêu cầu mượn sách đã được gửi thành công! Vui lòng chờ thư viện duyệt yêu cầu.",
                    yeuCauId = yeuCau.ID_YeuCau
                });
            }
            catch (Exception ex)
            {
                return Json(new { 
                    success = false, 
                    message = "Có lỗi xảy ra khi xử lý yêu cầu. Vui lòng thử lại sau." 
                });
            }
        }

        // View lỗi
        public IActionResult Error()
        {
            return View();
        }
    }

    // DTO cho yêu cầu mượn sách qua QR
    public class TaoYeuCauMuonRequest
    {
        public int ID_Sach { get; set; }
        public string Email { get; set; }
        public int SoLuongMuon { get; set; } = 1;
        public DateTime? NgayMuonMongMuon { get; set; }
        public DateTime? NgayTraDuKien { get; set; }
        public string? LyDoMuon { get; set; }
    }
} 