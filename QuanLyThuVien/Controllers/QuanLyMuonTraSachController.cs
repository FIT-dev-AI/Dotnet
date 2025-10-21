using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyThuVien.Data;
using QuanLyThuVien.Models;
using QuanLyThuVien.Services;

namespace QuanLyThuVien.Controllers
{
    public class QuanLyMuonTraSachController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IThongBaoService? _thongBaoService;
        
        public QuanLyMuonTraSachController(ApplicationDbContext db, IThongBaoService? thongBaoService = null)
        {
            _db = db;
            _thongBaoService = thongBaoService;
        }

        // Mã tài khoản đăng nhập
        private int idDN = LoginController.id;

        // Helper method để kiểm tra vai trò người dùng
        private string GetCurrentUserRole()
        {
            return LoginController.layout?.VaiTro ?? "";
        }

        // Helper method để kiểm tra quyền chỉnh sửa phiếu đã trả
        private bool CanEditReturnedBorrowCard()
        {
            var role = GetCurrentUserRole();
            return role == "Admin"; // Chỉ Admin mới được sửa phiếu đã trả
        }

        // Helper method để kiểm tra quyền chỉnh sửa phiếu đang mượn
        private bool CanEditActiveBorrowCard()
        {
            var role = GetCurrentUserRole();
            return role == "Admin" || role == "Thủ thư"; // Admin và Thủ thư được sửa phiếu đang mượn
        }

        // Get view sách đang mượn
        public IActionResult ViewSachMuon()
        {
            LinkedList<SachMuon> lstPhieuMuon = new LinkedList<SachMuon>();
            
            try
            {
                // Sử dụng LINQ join giống như ViewSachTra nhưng với TrangThai == "DangMuon" (đang mượn)
                var obj = from s in _db.Saches
                          from dg in _db.DocGias
                          from ctpm in _db.CTPhieuMuon
                          from ttv in _db.TheThuViens
                          from pm in _db.PhieuMuons
                          from tt in _db.ThuThus
                          where s.ID_Sach == ctpm.ID_Sach 
                                && dg.ID_The == ttv.ID_The 
                                && ctpm.ID_PhieuMuon == pm.ID_PhieuMuon 
                                && ttv.ID_The == pm.ID_The 
                                && tt.ID_ThuThu == pm.ID_ThuThu
                                && ctpm.TrangThai == TrangThaiCTPhieuMuon.DangMuon  // Sử dụng string constant
                          select new
                          {
                              sachMuon = new SachMuon(
                                  pm.ID_PhieuMuon,
                                  tt.TenThuThu,
                                  ttv.ID_The,
                                  dg.TenDocGia,
                                  s.ID_Sach,
                                  s.TenSach,
                                  ctpm.SoLuongMuon,
                                  pm.NgayTaoPhieu,
                                  pm.NgayHenTra,
                                  pm.GhiChuMuon
                              )
                          };

                foreach (var item in obj)
                {
                    lstPhieuMuon.AddLast(item.sachMuon);
                }
            }
            catch (Exception ex)
            {
                TempData["error"] = "Lỗi khi tải danh sách phiếu mượn: " + ex.Message;
            }

            return View(lstPhieuMuon);
        }

        // Get view lập phiếu mượn
        public IActionResult CreatePhieuMuon()
        {
            return View();
        }

        // Post lập phiếu mượn
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SachMuon model)
        {
            // Kiểm tra đăng nhập
            if (idDN <= 0)
            {
                TempData["error"] = "Vui lòng đăng nhập lại để tiếp tục!";
                return RedirectToAction("Index", "Login");
            }

            // Kiểm tra mã thẻ thư viện, mã sách có tồn tại không
            var theThuVien = _db.TheThuViens.Find(model.MaTheThuVien);
            var sach = _db.Saches.Find(model.MaSach);
            
            // Lấy mã thủ thư - xử lý khác nhau cho Admin và Thủ thư
            int maThuThu = 0;
            var currentRole = GetCurrentUserRole();
            
            if (currentRole == "Admin")
            {
                // Admin có thể chọn thủ thư nào (lấy thủ thư đầu tiên có sẵn)
                var firstThuThu = _db.ThuThus.FirstOrDefault();
                if (firstThuThu != null)
                {
                    maThuThu = firstThuThu.ID_ThuThu;
                }
            }
            else if (currentRole == "Thủ thư")
            {
                // Thủ thư chỉ có thể lập phiếu với tài khoản của mình
                var thuthu = _db.ThuThus.FirstOrDefault(tt => tt.ID_TaiKhoan == idDN);
                if (thuthu != null)
                {
                    maThuThu = thuthu.ID_ThuThu;
                }
            }
            
            // Kiểm tra validation cơ bản trước
            if (theThuVien == null)
                ModelState.AddModelError("MaTheThuVien", "Mã thẻ thư viện không tồn tại!");
            if (sach == null)
                ModelState.AddModelError("MaSach", "Mã sách không tồn tại!");
            if (model.SoLuongMuon <= 0)
                ModelState.AddModelError("SoLuongMuon", "Số lượng mượn phải lớn hơn 0");
            if (maThuThu == 0)
            {
                if (currentRole == "Admin")
                    ModelState.AddModelError("", "Không tìm thấy thủ thư trong hệ thống. Vui lòng thêm ít nhất một thủ thư!");
                else
                    ModelState.AddModelError("", "Không tìm thấy thông tin thủ thư. Vui lòng đăng nhập lại!");
            }

            // Chỉ kiểm tra số lượng khi sach không null
            bool isSoLuongSach = false;
            if (sach != null)
            {
                // True nếu số lượng sách mượn lớn hơn số lượng sách tồn kho
                isSoLuongSach = sach.SoLuong - model.SoLuongMuon < 0 ? true : false;
                if (isSoLuongSach)
                    ModelState.AddModelError("SoLuongMuon", "Số lượng sách trong kho không đủ!");
            }

            if (theThuVien != null && sach != null && !isSoLuongSach && model.SoLuongMuon > 0 && maThuThu > 0)
            {
                try
                {
                    // Thêm dữ liệu vào bảng phiếu mượn
                    PhieuMuon pm = new PhieuMuon();
                    pm.NgayTaoPhieu = model.NgayTaoPhieu;
                    pm.NgayHenTra = model.NgayHenTra;
                    pm.ID_ThuThu = maThuThu;
                    pm.ID_The = model.MaTheThuVien;
                    if (string.IsNullOrEmpty(model.GhiChuMuon))
                        pm.GhiChuMuon = "Trống";
                    else
                        pm.GhiChuMuon = model.GhiChuMuon;

                    await _db.PhieuMuons.AddAsync(pm);
                    await _db.SaveChangesAsync();

                    // Thêm dữ liệu vào bảng chi tiết phiếu mượn
                    CTPhieuMuon ctpm = new CTPhieuMuon();
                    // Lấy mã phiếu mượn vừa thêm vào cơ sở dữ liệu
                    int maPM = _db.PhieuMuons.Max(id => id.ID_PhieuMuon);
                    ctpm.ID_PhieuMuon = maPM;
                    ctpm.ID_Sach = model.MaSach;
                    ctpm.GhiChuTra = "Trống";
                    // Trạng thái: "DangMuon" -> đang mượn, "DaTra" -> đã trả
                    ctpm.TrangThai = TrangThaiCTPhieuMuon.DangMuon;
                    ctpm.SoLuongMuon = model.SoLuongMuon;
                    await _db.CTPhieuMuon.AddAsync(ctpm);
                    await _db.SaveChangesAsync();

                    // Sửa lại số lượng sách khi lập phiếu mượn
                    await UpdateSach(model.MaSach, model.SoLuongMuon);

                    var thuThuName = _db.ThuThus.FirstOrDefault(tt => tt.ID_ThuThu == maThuThu)?.TenThuThu ?? "Không xác định";
                    TempData["success"] = $"Lập phiếu mượn thành công. Thủ thư xử lý: {thuThuName}";
                    return RedirectToAction("ViewSachMuon");
                } catch(Exception ex)
                {
                    TempData["error"] = "Lỗi khi tạo phiếu mượn: " + (ex.InnerException?.Message ?? ex.Message);
                    return View("CreatePhieuMuon", model);
                }

            }
            return View("CreatePhieuMuon", model);
        }

        // Phương thức cập nhật số lượng sách khi tạo phiếu mượn
        public async Task UpdateSach(int maSach, int soLuongMuon)
        {
            var sachObj = _db.Saches.Find(maSach);
            int soLuongNew = sachObj.SoLuong - soLuongMuon;
            if(sachObj != null)
            {
                sachObj.SoLuong = soLuongNew;
                _db.Saches.Update(sachObj);
                await _db.SaveChangesAsync();
            }
        }

        // Phương thức cập nhật số lượng sách khi sửa phiếu mượn
        public async Task UpdateSach(int maSach, int soLuongOld, int soLuongNew)
        {
            var sachObj = _db.Saches.Find(maSach);
            int soLuong = sachObj.SoLuong - soLuongNew + soLuongOld;
            if (sachObj != null)
            {
                sachObj.SoLuong = soLuong;
                _db.Saches.Update(sachObj);
                await _db.SaveChangesAsync();
            }
        }

        // Phương thức cập nhật số lượng sách khi xóa phiếu mượn
        public async Task UpdateSachWhenDelete(int maSach, int soLuongMuon)
        {
            Sach? s = _db.Saches.Find(maSach);
            int soLuongNew = s.SoLuong + soLuongMuon;
            if (s != null)
            {
                s.SoLuong = soLuongNew;
                _db.Saches.Update(s);
                await _db.SaveChangesAsync();
            }
        }

        // Get view edit 
        public IActionResult Edit(int? id)
        {
            // Kiểm tra quyền truy cập
            if (!CanEditActiveBorrowCard())
            {
                TempData["error"] = "Bạn không có quyền chỉnh sửa phiếu mượn!";
                return RedirectToAction("ViewSachMuon");
            }

            if (id == null)
                return NotFound();

            var data = from tt in _db.ThuThus
                      from pm in _db.PhieuMuons
                      from ctpm in _db.CTPhieuMuon
                      from dg in _db.DocGias
                      from s in _db.Saches
                      from ttv in _db.TheThuViens
                      where (pm.ID_PhieuMuon == ctpm.ID_PhieuMuon && pm.ID_The == ttv.ID_The
                            && pm.ID_ThuThu == tt.ID_ThuThu && ttv.ID_The == dg.ID_The
                            && ctpm.ID_Sach == s.ID_Sach && pm.ID_PhieuMuon == id)
                      select new
                      {
                          MaPM = pm.ID_PhieuMuon,
                          TenNguoiTao = tt.TenThuThu,
                          MaTheTV = ttv.ID_The,
                          TenDg = dg.TenDocGia,
                          MaSach = s.ID_Sach,
                          TenSach = s.TenSach,
                          SoLuongMuon = ctpm.SoLuongMuon,
                          NgayTaoPM = pm.NgayTaoPhieu,
                          NgayHenTra = pm.NgayHenTra,
                          GhiChuMuon = pm.GhiChuMuon
                      };

            SachMuon? obj = new SachMuon();
            foreach(var i in data)
            {
                obj = new SachMuon(i.MaPM, i.TenNguoiTao, i.MaTheTV, i.TenDg, i.MaSach,
                    i.TenSach, i.SoLuongMuon, i.NgayTaoPM, i.NgayHenTra, i.GhiChuMuon);
            }

            if (obj == null)
                return NotFound();

            return View(obj);
        }

        // Post edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(SachMuon model)
        {
            // Kiểm tra quyền truy cập
            if (!CanEditActiveBorrowCard())
            {
                TempData["error"] = "Bạn không có quyền chỉnh sửa phiếu mượn!";
                return RedirectToAction("ViewSachMuon");
            }
            // Lấy số sách mượn của bảng CTPhieuMuon khi chưa sửa chi tiết phiếu mượn
            var CTPhieuMuon = from ctpm in _db.CTPhieuMuon
                             where ctpm.ID_PhieuMuon == model.MaPhieuMuon
                             select ctpm.SoLuongMuon;
            int soLuongOld = 0;
            foreach(var data in CTPhieuMuon)
            {
                soLuongOld = data;
                break;
            }

            // Kiểm tra mã thẻ thư viện, mã sách có tồn tại không
            var theThuVien = _db.TheThuViens.Find(model.MaTheThuVien);
            var sach = _db.Saches.Find(model.MaSach);
            
            // Kiểm tra validation cơ bản trước
            if (theThuVien == null)
                ModelState.AddModelError("MaTheThuVien", "Mã thẻ thư viện không tồn tại!");
            if (sach == null)
                ModelState.AddModelError("MaSach", "Mã sách không tồn tại!");
            if (model.SoLuongMuon <= 0)
                ModelState.AddModelError("SoLuongMuon", "Số lượng mượn phải lớn hơn 0");

            // Chỉ kiểm tra số lượng khi sach không null
            bool isSoLuongSach = false;
            if (sach != null)
            {
                // True nếu số lượng sách mượn lớn hơn số lượng sách tồn kho
                isSoLuongSach = sach.SoLuong - model.SoLuongMuon + soLuongOld < 0 ? true : false;
                if (isSoLuongSach)
                    ModelState.AddModelError("SoLuongMuon", "Số lượng sách trong kho không đủ!");
            }

            if (theThuVien != null && sach != null && !isSoLuongSach && model.SoLuongMuon > 0)
            {
                try
                {
                    // Lấy mã thủ thư
                    var thuthu = from tt in _db.ThuThus
                                 where tt.ID_TaiKhoan == idDN
                                 select tt;
                    int maThuThu = 0;
                    foreach (var tt in thuthu)
                    {
                        maThuThu = tt.ID_ThuThu;
                    }

                    // Sửa dữ liệu bảng phiếu mượn
                    PhieuMuon pm = new PhieuMuon();
                    pm.NgayTaoPhieu = model.NgayTaoPhieu;
                    pm.NgayHenTra = model.NgayHenTra;
                    pm.ID_ThuThu = maThuThu;
                    pm.ID_The = model.MaTheThuVien;
                    if (string.IsNullOrEmpty(model.GhiChuMuon))
                        pm.GhiChuMuon = "Trống";
                    else
                        pm.GhiChuMuon = model.GhiChuMuon;

                    _db.PhieuMuons.Update(pm);
                    await _db.SaveChangesAsync();

                    // Sửa dữ liệu bảng chi tiết phiếu mượn
                    CTPhieuMuon ctpm = new CTPhieuMuon();
                    ctpm.ID_PhieuMuon = model.MaPhieuMuon;
                    ctpm.ID_Sach = model.MaSach;
                    ctpm.GhiChuTra = "Trống";
                    // Trạng thái: "DangMuon" -> đang mượn, "DaTra" -> đã trả
                    ctpm.TrangThai = TrangThaiCTPhieuMuon.DangMuon;
                    ctpm.SoLuongMuon = model.SoLuongMuon;
                    _db.CTPhieuMuon.Update(ctpm);
                    await _db.SaveChangesAsync();

                    // Sửa lại số lượng sách khi sửa phiếu mượn
                    UpdateSach(model.MaSach, soLuongOld, model.SoLuongMuon);

                    TempData["success"] = "Sửa phiếu mượn thành công";
                    return RedirectToAction("ViewSachMuon");
                }
                catch (Exception ex)
                {
                    TempData["error"] = ex.InnerException.Message;
                    return View("CreatePhieuMuon", model);
                }

            }
            return View(model);
        }

        // Get view Delete
        public IActionResult Delete(int? id)
        {
            // Kiểm tra quyền truy cập
            if (!CanEditActiveBorrowCard())
            {
                TempData["error"] = "Bạn không có quyền xóa phiếu mượn!";
                return RedirectToAction("ViewSachMuon");
            }

            if (id == null)
                return NotFound();

            var data = from tt in _db.ThuThus
                       from pm in _db.PhieuMuons
                       from ctpm in _db.CTPhieuMuon
                       from dg in _db.DocGias
                       from s in _db.Saches
                       from ttv in _db.TheThuViens
                       where (pm.ID_PhieuMuon == ctpm.ID_PhieuMuon && pm.ID_The == ttv.ID_The
                             && pm.ID_ThuThu == tt.ID_ThuThu && ttv.ID_The == dg.ID_The
                             && ctpm.ID_Sach == s.ID_Sach && pm.ID_PhieuMuon == id)
                       select new
                       {
                           MaPM = pm.ID_PhieuMuon,
                           TenNguoiTao = tt.TenThuThu,
                           MaTheTV = ttv.ID_The,
                           TenDg = dg.TenDocGia,
                           MaSach = s.ID_Sach,
                           TenSach = s.TenSach,
                           SoLuongMuon = ctpm.SoLuongMuon,
                           NgayTaoPM = pm.NgayTaoPhieu,
                           NgayHenTra = pm.NgayHenTra,
                           GhiChuMuon = pm.GhiChuMuon
                       };

            SachMuon? obj = new SachMuon();
            foreach (var i in data)
            {
                obj = new SachMuon(i.MaPM, i.TenNguoiTao, i.MaTheTV, i.TenDg, i.MaSach,
                    i.TenSach, i.SoLuongMuon, i.NgayTaoPM, i.NgayHenTra, i.GhiChuMuon);
            }

            if (obj == null)
                return NotFound();
            return View(obj);
        }

        // Post delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePost(int? maPhieuMuon)
        {
            // Kiểm tra quyền truy cập
            if (!CanEditActiveBorrowCard())
            {
                TempData["error"] = "Bạn không có quyền xóa phiếu mượn!";
                return RedirectToAction("ViewSachMuon");
            }

            if(maPhieuMuon != null)
            {
                try
                {
                    // Select dữ liệu bảng chi tiết phiếu mượn qua mã phiếu mượn
                    CTPhieuMuon? ctpm = _db.CTPhieuMuon.First(e => e.ID_PhieuMuon == maPhieuMuon);

                    // Select dữ liệu bảng phiếu mượn qua mã phiếu mượn
                    PhieuMuon? pm = _db.PhieuMuons.Find(maPhieuMuon);

                    if (ctpm != null && pm != null)
                    {
                        _db.Remove(ctpm);
                        _db.PhieuMuons.Remove(pm);
                        await _db.SaveChangesAsync();

                        await UpdateSachWhenDelete(ctpm.ID_Sach, ctpm.SoLuongMuon);

                        TempData["success"] = "Xóa phiếu mượn thành công";
                        return RedirectToAction("ViewSachMuon");
                    }
                }
                catch (Exception ex)
                {
                    TempData["error"] = ex.InnerException.Message;
                    return View("Delete", maPhieuMuon);
                }
            }
            return NotFound();
        }

        // Get view sách đã trả
        public IActionResult ViewSachTra()
        {
            var obj = from s in _db.Saches
                      from dg in _db.DocGias
                      from ctpm in _db.CTPhieuMuon
                      from ttv in _db.TheThuViens
                      from pm in _db.PhieuMuons
                      where s.ID_Sach == ctpm.ID_Sach && dg.ID_The == ttv.ID_The && ctpm.ID_PhieuMuon == pm.ID_PhieuMuon && ttv.ID_The == pm.ID_The && ctpm.TrangThai == TrangThaiCTPhieuMuon.DaTra
                      select new
                      {
                          sachTra = new SachTra(ctpm.ID_PhieuMuon, s.ID_Sach, s.TenSach, ttv.ID_The, dg.TenDocGia, ctpm.SoLuongMuon, ctpm.NgayTra, ctpm.GhiChuTra)
                      };

            LinkedList<SachTra> lstSachTra = new LinkedList<SachTra>();
            foreach(var item in obj)
            {
                lstSachTra.AddLast(item.sachTra);
            }

            return View(lstSachTra);
        }

        // QUẢN LÝ YÊU CẦU MƯỢN SÁCH

        // Danh sách tất cả yêu cầu chờ duyệt
        public async Task<IActionResult> QuanLyYeuCau(string loaiYeuCau = "All", string trangThai = "ChoDuyet", int page = 1, int pageSize = 10)
        {
            var query = _db.YeuCauMuonSaches
                .Include(y => y.DocGia)
                .Include(y => y.Sach)
                .AsQueryable();

            // Lọc theo loại yêu cầu
            if (loaiYeuCau.Equals("Muon", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(y => y.LoaiYeuCau == LoaiYeuCau.Muon);
            }
            else if (loaiYeuCau.Equals("Tra", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(y => y.LoaiYeuCau == LoaiYeuCau.Tra);
            }

            // Lọc theo trạng thái
            if (!string.IsNullOrEmpty(trangThai) && !trangThai.Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(y => y.TrangThai == trangThai);
            }
            
            // Thống kê cho Yêu cầu mượn
            var muonQuery = _db.YeuCauMuonSaches.Where(y => y.LoaiYeuCau == LoaiYeuCau.Muon);
            ViewBag.ThongKeMuon = new
            {
                ChoDuyet = await muonQuery.CountAsync(y => y.TrangThai == TrangThaiYeuCauMuon.ChoDuyet),
                DaLapPhieu = await muonQuery.CountAsync(y => y.TrangThai == TrangThaiYeuCauMuon.DaLapPhieu),
                BiTuChoi = await muonQuery.CountAsync(y => y.TrangThai == TrangThaiYeuCauMuon.BiTuChoi),
                DaHuy = await muonQuery.CountAsync(y => y.TrangThai == TrangThaiYeuCauMuon.DaHuy),
                TongSo = await muonQuery.CountAsync()
            };

            // Thống kê cho Yêu cầu trả
            var traQuery = _db.YeuCauMuonSaches.Where(y => y.LoaiYeuCau == LoaiYeuCau.Tra);
            ViewBag.ThongKeTra = new
            {
                ChoDuyet = await traQuery.CountAsync(y => y.TrangThai == TrangThaiYeuCauMuon.ChoDuyet),
                DaChapThuan = await traQuery.CountAsync(y => y.TrangThai == TrangThaiYeuCauMuon.DaChapThuan),
                BiTuChoi = await traQuery.CountAsync(y => y.TrangThai == TrangThaiYeuCauMuon.BiTuChoi),
                TongSo = await traQuery.CountAsync()
            };


            // Phân trang
            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            var yeuCaus = await query.OrderByDescending(y => y.NgayTaoYeuCau)
                                     .Skip((page - 1) * pageSize)
                                     .Take(pageSize)
                                     .ToListAsync();

            ViewBag.TotalPages = totalPages;
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;
            ViewBag.TrangThaiFilter = trangThai;
            ViewBag.LoaiYeuCauFilter = loaiYeuCau;

            return View(yeuCaus);
        }

        // Chi tiết yêu cầu
        public async Task<IActionResult> ChiTietYeuCau(int id)
        {
            if (idDN <= 0)
            {
                TempData["error"] = "Vui lòng đăng nhập lại để tiếp tục!";
                return RedirectToAction("Index", "Login");
            }

            var currentRole = GetCurrentUserRole();
            if (currentRole != "Admin" && currentRole != "Thủ thư")
            {
                TempData["error"] = "Bạn không có quyền truy cập chức năng này!";
                return RedirectToAction("Index", "Home");
            }

            try
            {
                var yeuCau = await _db.YeuCauMuonSaches
                    .Include(y => y.DocGia)
                    .Include(y => y.Sach)
                    .ThenInclude(s => s.TacGia)
                    .Include(y => y.Sach)
                    .ThenInclude(s => s.TheLoai)
                    .FirstOrDefaultAsync(y => y.ID_YeuCau == id);

                if (yeuCau == null)
                {
                    TempData["error"] = "Không tìm thấy yêu cầu này!";
                    return RedirectToAction("QuanLyYeuCau");
                }

                return View(yeuCau);
            }
            catch (Exception ex)
            {
                TempData["error"] = "Lỗi khi tải chi tiết yêu cầu: " + ex.Message;
                return RedirectToAction("QuanLyYeuCau");
            }
        }

        // Phê duyệt yêu cầu (chuyển sang trạng thái "Đã chấp thuận")
        [HttpPost]
        public async Task<IActionResult> PheDuyetYeuCau(int id, string ghiChuDuyet = "")
        {
            if (idDN <= 0)
            {
                return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại." });
            }

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                var yeuCau = await _db.YeuCauMuonSaches
                    .Include(yc => yc.DocGia)
                    .ThenInclude(dg => dg.TaiKhoan)
                    .Include(yc => yc.Sach)
                    .FirstOrDefaultAsync(yc => yc.ID_YeuCau == id);

                if (yeuCau == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy yêu cầu." });
                }

                if (yeuCau.TrangThai != TrangThaiYeuCauMuon.ChoDuyet)
                {
                    return Json(new { success = false, message = "Yêu cầu này đã được xử lý trước đó." });
                }

                (bool success, string message, int? phieuMuonId) = await TuDongTaoPhieuMuon(yeuCau);

                if (!success)
                {
                    await transaction.RollbackAsync();
                    return Json(new { success = false, message });
                }

                yeuCau.TrangThai = TrangThaiYeuCauMuon.DaLapPhieu;
                yeuCau.NgayXuLy = DateTime.Now;
                yeuCau.GhiChuDuyet = string.IsNullOrEmpty(ghiChuDuyet) ? "Đã duyệt và tạo phiếu mượn tự động." : ghiChuDuyet;
                yeuCau.ID_NguoiDuyet = idDN;
                
                if (_thongBaoService != null && yeuCau.DocGia?.TaiKhoan != null)
                {
                    var thongBaoMoi = new ThongBao
                    {
                        ID_DocGia = yeuCau.ID_DocGia,
                        TieuDe = "Yêu cầu mượn sách đã được duyệt",
                        NoiDung = $"Yêu cầu mượn sách '{yeuCau.Sach.TenSach}' của bạn đã được duyệt. Phiếu mượn #{phieuMuonId} đã được tạo. Vui lòng đến thư viện để nhận sách.",
                        LoaiThongBao = "YeuCau",
                        MucDo = MucDoThongBao.QuanTrong
                    };
                    await _thongBaoService.CreateThongBaoAsync(thongBaoMoi);
                }

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Đã phê duyệt và tạo phiếu mượn thành công!" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        // Từ chối yêu cầu
        [HttpPost]
        public async Task<IActionResult> TuChoiYeuCau(int id, string lyDoTuChoi)
        {
            if (idDN <= 0)
            {
                return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại." });
            }
            if (string.IsNullOrWhiteSpace(lyDoTuChoi))
            {
                 return Json(new { success = false, message = "Lý do từ chối không được để trống." });
            }

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                 var yeuCau = await _db.YeuCauMuonSaches
                    .Include(yc => yc.DocGia)
                    .ThenInclude(dg => dg.TaiKhoan)
                    .Include(yc => yc.Sach)
                    .FirstOrDefaultAsync(yc => yc.ID_YeuCau == id);

                if (yeuCau == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy yêu cầu." });
                }
                if (yeuCau.TrangThai != TrangThaiYeuCauMuon.ChoDuyet)
                {
                    return Json(new { success = false, message = "Yêu cầu này đã được xử lý trước đó." });
                }

                yeuCau.TrangThai = TrangThaiYeuCauMuon.BiTuChoi;
                yeuCau.NgayXuLy = DateTime.Now;
                yeuCau.GhiChuDuyet = lyDoTuChoi;
                yeuCau.ID_NguoiDuyet = idDN;

                if (_thongBaoService != null && yeuCau.DocGia?.TaiKhoan != null)
                {
                    var thongBaoMoi = new ThongBao
                    {
                        ID_DocGia = yeuCau.ID_DocGia,
                        TieuDe = "Yêu cầu mượn sách bị từ chối",
                        NoiDung = $"Yêu cầu mượn sách '{yeuCau.Sach.TenSach}' của bạn đã bị từ chối. Lý do: {lyDoTuChoi}",
                        LoaiThongBao = "YeuCau",
                        MucDo = MucDoThongBao.QuanTrong
                    };
                    await _thongBaoService.CreateThongBaoAsync(thongBaoMoi);
                }

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Đã từ chối yêu cầu thành công." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        // Tự động tạo phiếu mượn khi phê duyệt
        private async Task<(bool Success, string Message, int? PhieuMuonId)> TuDongTaoPhieuMuon(YeuCauMuonSach yeuCau)
        {
            try
            {
                // Lấy thông tin thủ thư (người đang xử lý)
                int maThuThu = 0;
                var currentRole = GetCurrentUserRole();
                
                if (currentRole == "Admin")
                {
                    // Admin có thể chọn thủ thư nào (lấy thủ thư đầu tiên có sẵn)
                    var firstThuThu = await _db.ThuThus.FirstOrDefaultAsync();
                    if (firstThuThu != null)
                    {
                        maThuThu = firstThuThu.ID_ThuThu;
                    }
                }
                else if (currentRole == "Thủ thư")
                {
                    // Thủ thư chỉ có thể lập phiếu với tài khoản của mình
                    var thuthu = await _db.ThuThus.FirstOrDefaultAsync(tt => tt.ID_TaiKhoan == idDN);
                    if (thuthu != null)
                    {
                        maThuThu = thuthu.ID_ThuThu;
                    }
                }

                if (maThuThu == 0)
                {
                    return (false, "Không tìm thấy thủ thư để tạo phiếu mượn!", null);
                }

                // Lấy thông tin thẻ thư viện của độc giả
                var docGia = await _db.DocGias.FirstOrDefaultAsync(d => d.ID_DocGia == yeuCau.ID_DocGia);
                if (docGia == null)
                {
                    return (false, "Không tìm thấy thông tin độc giả!", null);
                }

                // Tạo phiếu mượn
                var phieuMuon = new PhieuMuon
                {
                    NgayTaoPhieu = DateTime.Now,
                    NgayHenTra = yeuCau.NgayTraDuKien,
                    ID_ThuThu = maThuThu,
                    ID_The = docGia.ID_The,
                    GhiChuMuon = $"Tự động tạo từ yêu cầu #{yeuCau.ID_YeuCau}. {yeuCau.LyDoMuon}"
                };

                await _db.PhieuMuons.AddAsync(phieuMuon);
                await _db.SaveChangesAsync();

                // Tạo chi tiết phiếu mượn
                var ctPhieuMuon = new CTPhieuMuon
                {
                    ID_PhieuMuon = phieuMuon.ID_PhieuMuon,
                    ID_Sach = yeuCau.ID_Sach,
                    SoLuongMuon = yeuCau.SoLuongMuon,
                    TrangThai = TrangThaiCTPhieuMuon.DangMuon,
                    GhiChuTra = "Chưa trả"
                };

                await _db.CTPhieuMuon.AddAsync(ctPhieuMuon);
                await _db.SaveChangesAsync();

                // Cập nhật số lượng sách
                await UpdateSach(yeuCau.ID_Sach, yeuCau.SoLuongMuon);

                return (true, "Tạo phiếu mượn thành công!", phieuMuon.ID_PhieuMuon);
            }
            catch (Exception ex)
            {
                return (false, "Lỗi khi tạo phiếu mượn: " + ex.Message, null);
            }
        }

        // Báo cáo thống kê yêu cầu
        public async Task<IActionResult> BaoCaoYeuCau(DateTime? tuNgay, DateTime? denNgay)
        {
            if (idDN <= 0)
            {
                TempData["error"] = "Vui lòng đăng nhập lại để tiếp tục!";
                return RedirectToAction("Index", "Login");
            }

            var currentRole = GetCurrentUserRole();
            if (currentRole != "Admin" && currentRole != "Thủ thư")
            {
                TempData["error"] = "Bạn không có quyền truy cập chức năng này!";
                return RedirectToAction("Index", "Home");
            }

            try
            {
                // Mặc định lấy dữ liệu 30 ngày gần nhất
                if (!tuNgay.HasValue || !denNgay.HasValue)
                {
                    denNgay = DateTime.Now.Date;
                    tuNgay = denNgay.Value.AddDays(-30);
                }

                var query = _db.YeuCauMuonSaches
                    .Include(y => y.DocGia)
                    .Include(y => y.Sach)
                    .Where(y => y.NgayTaoYeuCau.Date >= tuNgay.Value.Date && 
                               y.NgayTaoYeuCau.Date <= denNgay.Value.Date);

                var tongSoYeuCau = await query.CountAsync();
                var thongKeTheoTrangThai = await query
                    .GroupBy(y => y.TrangThai)
                    .Select(g => new { TrangThai = g.Key, SoLuong = g.Count() })
                    .ToListAsync();

                var thongKeTheoNgay = await query
                    .GroupBy(y => y.NgayTaoYeuCau.Date)
                    .Select(g => new { Ngay = g.Key, SoLuong = g.Count() })
                    .OrderBy(x => x.Ngay)
                    .ToListAsync();

                var thongKeTheoSach = await query
                    .GroupBy(y => new { y.ID_Sach, y.Sach.TenSach })
                    .Select(g => new { 
                        MaSach = g.Key.ID_Sach,
                        TenSach = g.Key.TenSach, 
                        SoLuongYeuCau = g.Count(),
                        TongSoLuongMuon = g.Sum(x => x.SoLuongMuon)
                    })
                    .OrderByDescending(x => x.SoLuongYeuCau)
                    .Take(10)
                    .ToListAsync();

                var baoCao = new
                {
                    TuNgay = tuNgay.Value,
                    DenNgay = denNgay.Value,
                    TongSoYeuCau = tongSoYeuCau,
                    ThongKeTheoTrangThai = thongKeTheoTrangThai,
                    ThongKeTheoNgay = thongKeTheoNgay,
                    ThongKeTheoSach = thongKeTheoSach
                };

                ViewBag.BaoCao = baoCao;
                ViewBag.TuNgay = tuNgay.Value.ToString("yyyy-MM-dd");
                ViewBag.DenNgay = denNgay.Value.ToString("yyyy-MM-dd");

                return View();
            }
            catch (Exception ex)
            {
                TempData["error"] = "Lỗi khi tạo báo cáo: " + ex.Message;
                return View();
            }
        }

        // Phê duyệt YÊU CẦU TRẢ SÁCH
        [HttpPost]
        public async Task<IActionResult> PheDuyetYeuCauTra(int id, string ghiChuDuyet = "")
        {
            if (idDN <= 0)
            {
                return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại." });
            }

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                var yeuCau = await _db.YeuCauMuonSaches
                    .Include(yc => yc.DocGia).ThenInclude(dg => dg.TaiKhoan)
                    .Include(yc => yc.Sach)
                    .FirstOrDefaultAsync(yc => yc.ID_YeuCau == id);

                if (yeuCau == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy yêu cầu trả sách." });
                }
                if (yeuCau.TrangThai != TrangThaiYeuCauMuon.ChoDuyet)
                {
                    return Json(new { success = false, message = "Yêu cầu này đã được xử lý trước đó." });
                }

                (bool success, string message) = await XuLyTraSachTuYeuCau(yeuCau, ghiChuDuyet);
                if (!success)
                {
                    await transaction.RollbackAsync();
                    return Json(new { success = false, message });
                }

                yeuCau.TrangThai = TrangThaiYeuCauMuon.DaChapThuan;
                yeuCau.NgayXuLy = DateTime.Now;
                yeuCau.GhiChuDuyet = string.IsNullOrEmpty(ghiChuDuyet) ? "Đã xác nhận trả sách." : ghiChuDuyet;
                yeuCau.ID_NguoiDuyet = idDN;

                if (_thongBaoService != null && yeuCau.DocGia?.TaiKhoan != null)
                {
                    var thongBaoMoi = new ThongBao
                    {
                        ID_DocGia = yeuCau.ID_DocGia,
                        TieuDe = "Yêu cầu trả sách đã được duyệt",
                        NoiDung = $"Yêu cầu trả sách '{yeuCau.Sach.TenSach}' của bạn đã được duyệt. Cảm ơn bạn đã trả sách đúng hạn!",
                        LoaiThongBao = "YeuCau",
                        MucDo = MucDoThongBao.Thuong
                    };
                    await _thongBaoService.CreateThongBaoAsync(thongBaoMoi);
                }
                
                await _db.SaveChangesAsync();
                await transaction.CommitAsync();
                
                return Json(new { success = true, message = "Phê duyệt yêu cầu trả sách thành công." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        // Từ chối YÊU CẦU TRẢ SÁCH
        [HttpPost]
        public async Task<IActionResult> TuChoiYeuCauTra(int id, string lyDoTuChoi)
        {
            if (idDN <= 0)
            {
                return Json(new { success = false, message = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại." });
            }
            if (string.IsNullOrWhiteSpace(lyDoTuChoi))
            {
                return Json(new { success = false, message = "Lý do từ chối không được để trống." });
            }

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                var yeuCau = await _db.YeuCauMuonSaches
                    .Include(yc => yc.DocGia).ThenInclude(dg => dg.TaiKhoan)
                    .Include(yc => yc.Sach)
                    .FirstOrDefaultAsync(yc => yc.ID_YeuCau == id);

                if (yeuCau == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy yêu cầu trả sách." });
                }
                if (yeuCau.TrangThai != TrangThaiYeuCauMuon.ChoDuyet)
                {
                    return Json(new { success = false, message = "Yêu cầu này đã được xử lý trước đó." });
                }

                yeuCau.TrangThai = TrangThaiYeuCauMuon.BiTuChoi;
                yeuCau.NgayXuLy = DateTime.Now;
                yeuCau.GhiChuDuyet = lyDoTuChoi;
                yeuCau.ID_NguoiDuyet = idDN;
                
                if (_thongBaoService != null && yeuCau.DocGia?.TaiKhoan != null)
                {
                    var thongBaoMoi = new ThongBao
                    {
                        ID_DocGia = yeuCau.ID_DocGia,
                        TieuDe = "Yêu cầu trả sách bị từ chối",
                        NoiDung = $"Yêu cầu trả sách '{yeuCau.Sach.TenSach}' của bạn đã bị từ chối. Lý do: {lyDoTuChoi}. Vui lòng liên hệ thủ thư để biết thêm chi tiết.",
                        LoaiThongBao = "YeuCau",
                        MucDo = MucDoThongBao.QuanTrong
                    };
                    await _thongBaoService.CreateThongBaoAsync(thongBaoMoi);
                }

                await _db.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new { success = true, message = "Đã từ chối yêu cầu trả sách." });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        // Helper xử lý việc trả sách từ yêu cầu
        private async Task<(bool Success, string Message)> XuLyTraSachTuYeuCau(YeuCauMuonSach yeuCau, string ghiChu)
        {
            var ctpm = await _db.CTPhieuMuon.FirstOrDefaultAsync(c => c.ID_PhieuMuon == yeuCau.ID_PhieuMuon_Tra && c.ID_Sach == yeuCau.ID_Sach_Tra);

            if (ctpm == null)
            {
                return (false, "Không tìm thấy chi tiết phiếu mượn tương ứng.");
            }
            if (ctpm.TrangThai == TrangThaiCTPhieuMuon.DaTra)
            {
                return (false, "Sách này đã được ghi nhận trả trước đó.");
            }

            // Cập nhật trạng thái thành đã trả
            ctpm.TrangThai = TrangThaiCTPhieuMuon.DaTra;
            ctpm.NgayTra = DateTime.Now;
            ctpm.GhiChuTra = string.IsNullOrEmpty(ghiChu) ? "Đã trả sách (xác nhận từ yêu cầu online)." : ghiChu;
            _db.CTPhieuMuon.Update(ctpm);

            // Cập nhật số lượng sách khi trả
            var sach = await _db.Saches.FindAsync(ctpm.ID_Sach);
            if(sach != null)
            {
                sach.SoLuong += ctpm.SoLuongMuon;
                _db.Saches.Update(sach);
            }

            // SaveChangesAsync sẽ được gọi ở hàm cha (PheDuyetYeuCauTra)
            return (true, "Xử lý trả sách thành công.");
        }

        // Action xử lý khi thủ thư nhấn nút trả sách trực tiếp
        [HttpGet]
        public async Task<IActionResult> TraSach(int idPhieuMuon, int idSach)
        {
            var currentRole = GetCurrentUserRole();
            if (currentRole != "Admin" && currentRole != "Thủ thư")
            {
                TempData["error"] = "Bạn không có quyền thực hiện thao tác này!";
                return RedirectToAction("ViewSachMuon");
            }

            try
            {
                var ctpm = await _db.CTPhieuMuon.FirstOrDefaultAsync(c => c.ID_PhieuMuon == idPhieuMuon && c.ID_Sach == idSach);

                if (ctpm == null)
                {
                    TempData["error"] = "Không tìm thấy thông tin mượn sách.";
                    return RedirectToAction("ViewSachMuon");
                }

                if (ctpm.TrangThai == TrangThaiCTPhieuMuon.DaTra)
                {
                    TempData["warning"] = "Sách này đã được ghi nhận trả trước đó.";
                    return RedirectToAction("ViewSachMuon");
                }

                // Cập nhật trạng thái
                ctpm.TrangThai = TrangThaiCTPhieuMuon.DaTra;
                ctpm.NgayTra = DateTime.Now;
                _db.CTPhieuMuon.Update(ctpm);

                // Cập nhật lại số lượng sách
                var sach = await _db.Saches.FindAsync(ctpm.ID_Sach);
                if (sach != null)
                {
                    sach.SoLuong += ctpm.SoLuongMuon;
                    _db.Saches.Update(sach);
                }

                await _db.SaveChangesAsync();

                TempData["success"] = "Đã ghi nhận trả sách thành công!";
            }
            catch (Exception ex)
            {
                TempData["error"] = "Có lỗi xảy ra khi ghi nhận trả sách: " + ex.Message;
            }

            return RedirectToAction("ViewSachMuon");
        }
    }
}
