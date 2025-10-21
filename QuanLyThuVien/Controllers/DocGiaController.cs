using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyThuVien.Data;
using QuanLyThuVien.Models;
using QuanLyThuVien.Services;

namespace QuanLyThuVien.Controllers
{
    public class DocGiaController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IThongBaoService _thongBaoService;
        private readonly IDatChoGiaHanService _datChoGiaHanService;

        public DocGiaController(ApplicationDbContext db, IThongBaoService thongBaoService, IDatChoGiaHanService datChoGiaHanService)
        {
            _db = db;
            _thongBaoService = thongBaoService;
            _datChoGiaHanService = datChoGiaHanService;
        }

        // Trang chủ độc giả
        public IActionResult Index()
        {
            // Kiểm tra đăng nhập
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return RedirectToAction("Index", "Login");
            }

            // Lấy thông tin độc giả
            var docGia = _db.DocGias
                .Include(d => d.TaiKhoan)
                .Include(d => d.TheThuVien)
                .FirstOrDefault(d => d.ID_TaiKhoan == LoginController.id);

            if (docGia == null)
            {
                TempData["error"] = "Không tìm thấy thông tin độc giả!";
                return RedirectToAction("Index", "Login");
            }

            // Thống kê cho dashboard
            var tongSachDangMuon = _db.CTPhieuMuon
                .Join(_db.PhieuMuons, ct => ct.ID_PhieuMuon, pm => pm.ID_PhieuMuon, (ct, pm) => new { ct, pm })
                .Where(x => x.pm.ID_The == docGia.ID_The && x.ct.TrangThai == TrangThaiCTPhieuMuon.DangMuon)
                .Sum(x => (int?)x.ct.SoLuongMuon) ?? 0;

            var sachQuaHan = _db.CTPhieuMuon
                .Join(_db.PhieuMuons, ct => ct.ID_PhieuMuon, pm => pm.ID_PhieuMuon, (ct, pm) => new { ct, pm })
                .Where(x => x.pm.ID_The == docGia.ID_The && 
                           x.ct.TrangThai == TrangThaiCTPhieuMuon.DangMuon && 
                           x.pm.NgayHenTra < DateTime.Now)
                .Count();

            var viewModel = new DocGiaDashboardViewModel
            {
                DocGia = docGia,
                TheThuVien = docGia.TheThuVien,
                SachDangMuonCount = tongSachDangMuon,
                SachQuaHanCount = sachQuaHan
            };

            return View(viewModel);
        }

        // Tra cứu sách
        public IActionResult TraCuuSach(string search = "", int theLoai = 0, int tacGia = 0, bool chiCoSan = false)
        {
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return RedirectToAction("Index", "Login");
            }

            var saches = _db.Saches
                .Include(s => s.TheLoai)
                .Include(s => s.TacGia)
                .AsQueryable();

            // Lọc theo trạng thái có sẵn
            if (chiCoSan)
            {
                saches = saches.Where(s => s.SoLuong > 0);
            }

            // Tìm kiếm theo tên sách
            if (!string.IsNullOrEmpty(search))
            {
                saches = saches.Where(s => s.TenSach.Contains(search));
            }

            // Lọc theo thể loại
            if (theLoai > 0)
            {
                saches = saches.Where(s => s.ID_TheLoai == theLoai);
            }

            // Lọc theo tác giả
            if (tacGia > 0)
            {
                saches = saches.Where(s => s.ID_TacGia == tacGia);
            }

            // Dropdown data
            ViewBag.TheLoais = _db.TheLoais.ToList();
            ViewBag.TacGias = _db.TacGias.ToList();
            ViewBag.Search = search;
            ViewBag.SelectedTheLoai = theLoai;
            ViewBag.SelectedTacGia = tacGia;
            ViewBag.ChiCoSan = chiCoSan;

            return View(saches.ToList());
        }

        // Lịch sử mượn sách
        public IActionResult LichSuMuon()
        {
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return RedirectToAction("Index", "Login");
            }

            var docGia = _db.DocGias.FirstOrDefault(d => d.ID_TaiKhoan == LoginController.id);
            if (docGia == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var lichSuMuon = _db.PhieuMuons
                .Include(pm => pm.ThuThu)
                .Include(pm => pm.CTPhieuMuon)
                    .ThenInclude(ct => ct.Sach)
                        .ThenInclude(s => s.TheLoai)
                .Include(pm => pm.CTPhieuMuon)
                    .ThenInclude(ct => ct.Sach)
                        .ThenInclude(s => s.TacGia)
                .Where(pm => pm.ID_The == docGia.ID_The)
                .OrderByDescending(pm => pm.NgayTaoPhieu)
                .ToList();

            return View(lichSuMuon);
        }

        // Thông tin cá nhân
        public IActionResult ThongTinCaNhan()
        {
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return RedirectToAction("Index", "Login");
            }

            var docGia = _db.DocGias
                .Include(d => d.TaiKhoan)
                .Include(d => d.TheThuVien)
                .FirstOrDefault(d => d.ID_TaiKhoan == LoginController.id);

            if (docGia == null)
            {
                return RedirectToAction("Index", "Login");
            }

            return View(docGia);
        }

        // Thông báo
        public IActionResult ThongBao()
        {
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return RedirectToAction("Index", "Login");
            }

            var docGia = _db.DocGias.FirstOrDefault(d => d.ID_TaiKhoan == LoginController.id);
            if (docGia == null)
            {
                return RedirectToAction("Index", "Login");
            }

            // Lấy sách sắp đến hạn trả (trong vòng 3 ngày)
            var sachSapDenHan = _db.CTPhieuMuon
                .Join(_db.PhieuMuons, ct => ct.ID_PhieuMuon, pm => pm.ID_PhieuMuon, (ct, pm) => new { ct, pm })
                .Join(_db.Saches, x => x.ct.ID_Sach, s => s.ID_Sach, (x, s) => new { x.ct, x.pm, s })
                .Where(x => x.pm.ID_The == docGia.ID_The && 
                           x.ct.TrangThai == TrangThaiCTPhieuMuon.DangMuon && 
                           x.pm.NgayHenTra >= DateTime.Now &&
                           x.pm.NgayHenTra <= DateTime.Now.AddDays(3))
                .Select(x => new
                {
                    TenSach = x.s.TenSach,
                    NgayHenTra = x.pm.NgayHenTra,
                    SoLuong = x.ct.SoLuongMuon
                })
                .ToList();

            // Lấy sách quá hạn
            var sachQuaHanTemp = _db.CTPhieuMuon
                .Join(_db.PhieuMuons, ct => ct.ID_PhieuMuon, pm => pm.ID_PhieuMuon, (ct, pm) => new { ct, pm })
                .Join(_db.Saches, x => x.ct.ID_Sach, s => s.ID_Sach, (x, s) => new { x.ct, x.pm, s })
                .Where(x => x.pm.ID_The == docGia.ID_The && 
                           x.ct.TrangThai == TrangThaiCTPhieuMuon.DangMuon && 
                           x.pm.NgayHenTra < DateTime.Now)
                .Select(x => new
                {
                    TenSach = x.s.TenSach,
                    NgayHenTra = x.pm.NgayHenTra,
                    SoLuong = x.ct.SoLuongMuon
                })
                .ToList();

            // Tính toán số ngày quá hạn sau khi lấy từ database
            var sachQuaHan = sachQuaHanTemp.Select(x => new
            {
                TenSach = x.TenSach,
                NgayHenTra = x.NgayHenTra,
                SoLuong = x.SoLuong,
                SoNgayQuaHan = (int)(DateTime.Now - x.NgayHenTra).TotalDays
            }).ToList();

            ViewBag.SachSapDenHan = sachSapDenHan;
            ViewBag.SachQuaHan = sachQuaHan;

            return View();
        }

        // Chi tiết sách
        public IActionResult ChiTietSach(int id)
        {
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return RedirectToAction("Index", "Login");
            }

            var sach = _db.Saches
                .Include(s => s.TheLoai)
                .Include(s => s.TacGia)
                .FirstOrDefault(s => s.ID_Sach == id);

            if (sach == null)
            {
                return NotFound();
            }

            // Lấy ID độc giả từ session hoặc context
            var docGiaId = _db.DocGias.FirstOrDefault(d => d.ID_TaiKhoan == LoginController.id)?.ID_DocGia;

            // Tạo ViewModel
            var viewModel = new ChiTietSachViewModel
            {
                Sach = sach,
                DaDatCho = false,
                SoNguoiDatCho = 0
            };

            if (docGiaId.HasValue)
            {
                // Kiểm tra xem độc giả này đã đặt sách này chưa (và đang ở trạng thái chờ)
                viewModel.DaDatCho = _db.DatChos.Any(d => d.ID_Sach == id && 
                                                         d.ID_DocGia == docGiaId.Value && 
                                                         (d.TrangThai == TrangThaiDatCho.DangCho || d.TrangThai == TrangThaiDatCho.DaCoSach));
            }

            // Lấy số lượng người đang trong hàng đợi cho sách này
            viewModel.SoNguoiDatCho = _db.DatChos.Count(d => d.ID_Sach == id && d.TrangThai == TrangThaiDatCho.DangCho);

            return View(viewModel);
        }

        // POST: /DocGia/DatCho
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DatCho(int idSach)
        {
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return RedirectToAction("Index", "Login");
            }

            var docGia = _db.DocGias.FirstOrDefault(d => d.ID_TaiKhoan == LoginController.id);
            if (docGia == null)
            {
                TempData["error"] = "Không tìm thấy thông tin của bạn.";
                return RedirectToAction("ChiTietSach", new { id = idSach });
            }

            var errorMessage = await _datChoGiaHanService.KiemTraDieuKienDatChoAsync(docGia.ID_DocGia, idSach);
            if (!string.IsNullOrEmpty(errorMessage))
            {
                TempData["error"] = errorMessage;
                return RedirectToAction("ChiTietSach", new { id = idSach });
            }

            var result = await _datChoGiaHanService.DatChoSachAsync(docGia.ID_DocGia, idSach);

            if (result)
            {
                TempData["success"] = "Đặt chỗ sách thành công. Chúng tôi sẽ thông báo cho bạn khi có sách.";
            }
            else
            {
                TempData["error"] = "Đã có lỗi xảy ra trong quá trình đặt chỗ. Vui lòng thử lại.";
            }

            return RedirectToAction("ChiTietSach", new { id = idSach });
        }

        // === YÊU CẦU MƯỢN SÁCH ONLINE ===

        // Danh sách yêu cầu mượn sách của độc giả
        public IActionResult YeuCauMuonSach()
        {
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return RedirectToAction("Index", "Login");
            }

            var taiKhoanId = LoginController.id;
            var docGia = _db.DocGias.FirstOrDefault(d => d.ID_TaiKhoan == taiKhoanId);
            
            if (docGia == null)
            {
                TempData["error"] = "Không tìm thấy thông tin độc giả!";
                return RedirectToAction("Index");
            }

            var danhSachYeuCau = _db.YeuCauMuonSaches
                .Include(y => y.Sach)
                    .ThenInclude(s => s.TacGia)
                .Include(y => y.Sach)
                    .ThenInclude(s => s.TheLoai)
                .Include(y => y.NguoiDuyet)
                .Include(y => y.PhieuMuon)
                .Where(y => y.ID_DocGia == docGia.ID_DocGia)
                .OrderByDescending(y => y.NgayTaoYeuCau)
                .ToList();

            ViewBag.DocGia = docGia;
            ViewBag.SoYeuCauDangCho = danhSachYeuCau.Count(y => y.TrangThai == TrangThaiYeuCauMuon.ChoDuyet);
            
            return View(danhSachYeuCau);
        }

        // Tạo yêu cầu mượn sách
        [HttpGet]
        public IActionResult TaoYeuCauMuon(int id = 0)
        {
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return RedirectToAction("Index", "Login");
            }

            var taiKhoanId = LoginController.id;
            var docGia = _db.DocGias.FirstOrDefault(d => d.ID_TaiKhoan == taiKhoanId);
            
            if (docGia == null)
            {
                TempData["error"] = "Không tìm thấy thông tin độc giả!";
                return RedirectToAction("Index");
            }

            // Kiểm tra giới hạn yêu cầu
            var soYeuCauDangCho = _db.YeuCauMuonSaches.Count(y => y.ID_DocGia == docGia.ID_DocGia && 
                                                               y.TrangThai == TrangThaiYeuCauMuon.ChoDuyet);
            
            if (soYeuCauDangCho >= CauHinhYeuCauMuon.SoLuongYeuCauToiDa)
            {
                TempData["error"] = $"Bạn đã có {soYeuCauDangCho} yêu cầu đang chờ duyệt. Tối đa {CauHinhYeuCauMuon.SoLuongYeuCauToiDa} yêu cầu cùng lúc.";
                return RedirectToAction("YeuCauMuonSach");
            }

            var model = new YeuCauMuonSach
            {
                ID_DocGia = docGia.ID_DocGia,
                NgayMuonMongMuon = DateTime.Now.AddDays(1), // Mặc định ngày mai
                NgayTraDuKien = DateTime.Now.AddDays(CauHinhYeuCauMuon.SoNgayMuonMacDinh + 1),
                SoLuongMuon = 1
            };

            // Nếu có ID sách từ trang tra cứu
            if (id > 0)
            {
                var sach = _db.Saches.Include(s => s.TacGia).Include(s => s.TheLoai).FirstOrDefault(s => s.ID_Sach == id);
                if (sach != null)
                {
                    model.ID_Sach = id;
                    ViewBag.SachDaChon = sach;
                }
            }

            // Danh sách sách có thể mượn
            ViewBag.DanhSachSach = _db.Saches
                .Include(s => s.TacGia)
                .Include(s => s.TheLoai)
                .Where(s => s.SoLuong > 0)
                .OrderBy(s => s.TenSach)
                .ToList();

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TaoYeuCauMuon(YeuCauMuonSach model)
        {
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return RedirectToAction("Index", "Login");
            }

            var taiKhoanId = LoginController.id;
            var docGia = _db.DocGias.FirstOrDefault(d => d.ID_TaiKhoan == taiKhoanId);
            
            if (docGia == null)
            {
                TempData["error"] = "Không tìm thấy thông tin độc giả!";
                return RedirectToAction("Index");
            }

            // Validation
            var validationResult = await ValidateYeuCauMuonAsync(model, docGia.ID_DocGia);
            if (!string.IsNullOrEmpty(validationResult))
            {
                TempData["error"] = validationResult;
                return RedirectToAction("TaoYeuCauMuon", new { id = model.ID_Sach });
            }

            try
            {
                model.ID_DocGia = docGia.ID_DocGia;
                model.NgayTaoYeuCau = DateTime.Now;
                model.TrangThai = TrangThaiYeuCauMuon.ChoDuyet;

                await _db.YeuCauMuonSaches.AddAsync(model);
                await _db.SaveChangesAsync();

                // Tạo thông báo
                var thongBao = new ThongBao
                {
                    ID_DocGia = docGia.ID_DocGia,
                    TieuDe = "Yêu cầu mượn sách đã được tạo",
                    NoiDung = $"Yêu cầu mượn sách \"{_db.Saches.Find(model.ID_Sach)?.TenSach}\" đã được gửi và đang chờ phê duyệt.",
                    LoaiThongBao = "ThongTin",
                    MucDo = "Thap",
                    NgayTao = DateTime.Now,
                    DaDoc = false
                };
                await _thongBaoService.CreateThongBaoAsync(thongBao);

                TempData["success"] = "Tạo yêu cầu mượn sách thành công! Vui lòng chờ phê duyệt.";
                return RedirectToAction("YeuCauMuonSach");
            }
            catch (Exception ex)
            {
                TempData["error"] = "Có lỗi xảy ra khi tạo yêu cầu: " + ex.Message;
                return RedirectToAction("TaoYeuCauMuon", new { id = model.ID_Sach });
            }
        }

        // Hủy yêu cầu mượn sách
        [HttpPost]
        public async Task<IActionResult> HuyYeuCau(int id)
        {
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return Json(new { success = false, message = "Không có quyền truy cập!" });
            }

            var taiKhoanId = LoginController.id;
            var docGia = _db.DocGias.FirstOrDefault(d => d.ID_TaiKhoan == taiKhoanId);
            
            if (docGia == null)
            {
                return Json(new { success = false, message = "Không tìm thấy thông tin độc giả!" });
            }

            var yeuCau = await _db.YeuCauMuonSaches
                .Include(y => y.Sach)
                .FirstOrDefaultAsync(y => y.ID_YeuCau == id && y.ID_DocGia == docGia.ID_DocGia);

            if (yeuCau == null)
            {
                return Json(new { success = false, message = "Không tìm thấy yêu cầu!" });
            }

            if (!yeuCau.CoTheHuy)
            {
                return Json(new { success = false, message = "Yêu cầu này không thể hủy!" });
            }

            try
            {
                yeuCau.TrangThai = TrangThaiYeuCauMuon.DaHuy;
                yeuCau.NgayXuLy = DateTime.Now;
                yeuCau.GhiChuDuyet = "Độc giả hủy yêu cầu";

                await _db.SaveChangesAsync();

                // Tạo thông báo
                var thongBao = new ThongBao
                {
                    ID_DocGia = docGia.ID_DocGia,
                    TieuDe = "Yêu cầu mượn sách đã được hủy",
                    NoiDung = $"Bạn đã hủy yêu cầu mượn sách \"{yeuCau.Sach?.TenSach}\".",
                    LoaiThongBao = "ThongTin",
                    MucDo = "Thap",
                    NgayTao = DateTime.Now,
                    DaDoc = false
                };
                await _thongBaoService.CreateThongBaoAsync(thongBao);

                return Json(new { success = true, message = "Hủy yêu cầu thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        // Validation yêu cầu mượn sách
        private async Task<string> ValidateYeuCauMuonAsync(YeuCauMuonSach model, int docGiaId)
        {
            // Kiểm tra sách tồn tại
            var sach = await _db.Saches.FindAsync(model.ID_Sach);
            if (sach == null)
                return "Sách không tồn tại!";

            if (sach.SoLuong < model.SoLuongMuon)
                return "Số lượng sách trong kho không đủ!";

            // Kiểm tra ngày mượn
            if (model.NgayMuonMongMuon < DateTime.Now.Date.AddDays(CauHinhYeuCauMuon.SoNgayMuonToiThieu))
                return $"Ngày mượn phải sau ít nhất {CauHinhYeuCauMuon.SoNgayMuonToiThieu} ngày!";

            if (model.NgayMuonMongMuon > DateTime.Now.Date.AddDays(CauHinhYeuCauMuon.SoNgayMuonToiDa))
                return $"Ngày mượn không được quá {CauHinhYeuCauMuon.SoNgayMuonToiDa} ngày kể từ hôm nay!";

            if (model.NgayTraDuKien <= model.NgayMuonMongMuon)
                return "Ngày trả phải sau ngày mượn!";

            // Kiểm tra số lượng yêu cầu đang chờ
            var soYeuCauDangCho = await _db.YeuCauMuonSaches.CountAsync(y => y.ID_DocGia == docGiaId && 
                                                                           y.TrangThai == TrangThaiYeuCauMuon.ChoDuyet);
            
            if (soYeuCauDangCho >= CauHinhYeuCauMuon.SoLuongYeuCauToiDa)
                return $"Đã đạt giới hạn {CauHinhYeuCauMuon.SoLuongYeuCauToiDa} yêu cầu đang chờ duyệt!";

            // Kiểm tra đã yêu cầu sách này chưa
            var daYeuCau = await _db.YeuCauMuonSaches.AnyAsync(y => y.ID_DocGia == docGiaId && 
                                                                   y.ID_Sach == model.ID_Sach &&
                                                                   y.TrangThai == TrangThaiYeuCauMuon.ChoDuyet);
            if (daYeuCau)
                return "Bạn đã có yêu cầu mượn sách này đang chờ duyệt!";

            // Kiểm tra đang mượn sách này không
            var docGia = await _db.DocGias.FindAsync(docGiaId);
            var dangMuonSach = await _db.PhieuMuons
                .Include(p => p.CTPhieuMuon)
                .Where(p => p.ID_The == docGia.ID_The)
                .AnyAsync(p => p.CTPhieuMuon.Any(ct => ct.ID_Sach == model.ID_Sach && 
                                                      ct.TrangThai == TrangThaiCTPhieuMuon.DangMuon));
            
            if (dangMuonSach)
                return "Bạn đang mượn sách này!";

            return string.Empty; // Không có lỗi
        }

        // === YÊU CẦU TRẢ SÁCH ONLINE ===
        [HttpGet]
        public async Task<IActionResult> YeuCauTraSach()
        {
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return RedirectToAction("Index", "Login");
            }
            var taiKhoanId = LoginController.id;
            var docGia = await _db.DocGias.FirstOrDefaultAsync(d => d.ID_TaiKhoan == taiKhoanId);
            if (docGia == null)
            {
                TempData["error"] = "Không tìm thấy thông tin độc giả!";
                return RedirectToAction("Index");
            }
            // Lấy danh sách các sách đang mượn (CTPhieuMuon)
            var sachDangMuon = await _db.CTPhieuMuon
                .Include(ct => ct.Sach)
                .ThenInclude(s => s.TacGia)
                .Include(ct => ct.PhieuMuon)
                .Where(ct => ct.PhieuMuon.ID_The == docGia.ID_The && ct.TrangThai == TrangThaiCTPhieuMuon.DangMuon)
                .ToListAsync();
            // Lấy ID sách đã có yêu cầu trả đang chờ duyệt
            var idSachCoYeuCauTra = await _db.YeuCauMuonSaches
                .Where(y => y.ID_DocGia == docGia.ID_DocGia &&
                y.LoaiYeuCau == LoaiYeuCau.Tra &&
                y.TrangThai == TrangThaiYeuCauMuon.ChoDuyet)
                .Select(y => y.ID_Sach)
                .ToListAsync();
            ViewBag.IdSachCoYeuCauTra = idSachCoYeuCauTra;
            return View(sachDangMuon);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TaoYeuCauTraSach(int idPhieuMuon, int idSach, string lyDo)
        {
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return RedirectToAction("Index", "Login");
            }
            var taiKhoanId = LoginController.id;
            var docGia = await _db.DocGias.FirstOrDefaultAsync(d => d.ID_TaiKhoan == taiKhoanId);
            if (docGia == null)
            {
                TempData["error"] = "Không tìm thấy thông tin độc giả!";
                return RedirectToAction("YeuCauTraSach");
            }
            var ctpm = await _db.CTPhieuMuon
                                .Include(c => c.Sach) 
                                .FirstOrDefaultAsync(c => c.ID_PhieuMuon == idPhieuMuon && c.ID_Sach == idSach);

            if (ctpm == null)
            {
                return Json(new { success = false, message = "Không tìm thấy chi tiết phiếu mượn." });
            }

            var yeuCau = new YeuCauMuonSach
            {
                ID_DocGia = docGia.ID_DocGia,
                ID_Sach = ctpm.ID_Sach,
                LoaiYeuCau = LoaiYeuCau.Tra,
                SoLuongMuon = ctpm.SoLuongMuon, // Số lượng trả bằng số lượng đã mượn
                NgayTaoYeuCau = DateTime.Now,
                NgayMuonMongMuon = DateTime.Now, // Không áp dụng cho yêu cầu trả
                NgayTraDuKien = DateTime.Now, // Không áp dụng cho yêu cầu trả
                LyDoMuon = lyDo,
                TrangThai = TrangThaiYeuCauMuon.ChoDuyet,
                ID_PhieuMuon_Tra = ctpm.ID_PhieuMuon,
                ID_Sach_Tra = ctpm.ID_Sach
            };

            _db.YeuCauMuonSaches.Add(yeuCau);
            await _db.SaveChangesAsync();

            await _thongBaoService.CreateThongBaoAsync(new ThongBao
            {
                ID_DocGia = docGia.ID_DocGia,
                TieuDe = "Yêu cầu trả sách đã được gửi",
                NoiDung = $"Yêu cầu trả sách \"{ctpm.Sach.TenSach}\" đã được gửi và đang chờ phê duyệt.",
                LoaiThongBao = "ThongTin",
                MucDo = "Thap",
            });
            TempData["success"] = "Gửi yêu cầu trả sách thành công! Vui lòng chờ thư viện xác nhận.";
            return RedirectToAction("YeuCauTraSach");
        }
    }
} 