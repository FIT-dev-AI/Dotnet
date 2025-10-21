using Microsoft.AspNetCore.Mvc;
using QuanLyThuVien.Data;
using QuanLyThuVien.Models;
using Microsoft.Extensions.Localization;
using QuanLyThuVien.Services;
using QuanLyThuVien.Resources;

namespace QuanLyThuVien.Controllers
{
    public class LoginController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IStringLocalizer<SharedResource> _localizer;
        public LoginController(ApplicationDbContext db, IStringLocalizer<SharedResource> localizer)
        {
            _db = db;
            _localizer = localizer;
        }

        public static int id;
        // Model lưu thông tin tên đăng nhập, vai trò dùng chuyển dữ liệu qua _Layout.cshtml
        public static LayoutModel layout;

        public IActionResult Index()
        {
            return View();
        }

        //POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string taikhoan, string matkhau)
        {
            string username = taikhoan;
            string password = PasswordHelper.HashPassword(matkhau); // Hash password for comparison
            // Truy van linq kiem tra tai khoan dang nhap
            var obj = from tk in _db.TaiKhoans
                      where (tk.TenDangNhap == username && tk.MatKhau == password)
                      select tk;
            foreach (var taiKhoan in obj)
            {
                id = taiKhoan.ID_TaiKhoan;
                layout = new LayoutModel(taiKhoan.TenDangNhap, taiKhoan.VaiTro);

                if (taiKhoan.VaiTro == "Admin" || taiKhoan.VaiTro == "Thủ thư")
                {
                    return RedirectToAction("Index", "Home");
                }
                else if (taiKhoan.VaiTro == "Độc giả")
                {
                    return RedirectToAction("Index", "DocGia");
                }
                else
                {
                    TempData["error"] = _localizer["Login_InvalidRole"].ToString();
                    return View("Index");
                }
            }
            TempData["error"] = _localizer["Login_InvalidAccount"].ToString();
            return View("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            return View("Index");
        }

        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Check if username already exists
                if (_db.TaiKhoans.Any(tk => tk.TenDangNhap == model.TenDangNhap))
                {
                    ModelState.AddModelError("TenDangNhap", _localizer["Register_UsernameExists"]);
                    return View(model);
                }

                // Check if email already exists
                if (_db.DocGias.Any(dg => dg.Email == model.Email))
                {
                    ModelState.AddModelError("Email", _localizer["Register_EmailExists"]);
                    return View(model);
                }

                // Create new TheThuVien first
                var theThuVien = new TheThuVien
                {
                    NgayBD = DateTime.Now,
                    NgayHetHan = DateTime.Now.AddYears(1), // Card is valid for 1 year
                    GhiChu = "Tạo tự động khi đăng ký"
                };
                _db.TheThuViens.Add(theThuVien);

                // Create new TaiKhoan
                var taiKhoan = new TaiKhoan
                {
                    TenDangNhap = model.TenDangNhap,
                    MatKhau = PasswordHelper.HashPassword(model.MatKhau), // Hash the password
                    VaiTro = "Độc giả"
                };
                _db.TaiKhoans.Add(taiKhoan);

                // Create new DocGia and link them
                var docGia = new DocGia
                {
                    TenDocGia = model.TenDocGia,
                    GioiTinh = model.GioiTinh,
                    NgaySinh = model.NgaySinh,
                    SoCCCD = model.SoCCCD,
                    DiaChi = model.DiaChi,
                    SDT = model.SDT,
                    Email = model.Email,
                    TaiKhoan = taiKhoan, // Link to TaiKhoan object
                    TheThuVien = theThuVien // Link to TheThuVien object
                };
                _db.DocGias.Add(docGia);

                // Save all changes in one transaction
                await _db.SaveChangesAsync();

                TempData["success"] = _localizer["Register_Success"].ToString();
                return RedirectToAction("Index");
            }

            return View(model);
        }
    }
}