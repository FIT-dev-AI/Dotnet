using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Diagnostics;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore.Design.Internal;
using Microsoft.EntityFrameworkCore.Metadata;
using QuanLyThuVien.Data;
using QuanLyThuVien.Models;
using QuanLyThuVien.Services;

namespace QuanLyThuVien.Controllers
{
    public class QuanLySachController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IQrCodeService _qrCodeService;

        public QuanLySachController(ApplicationDbContext db, IQrCodeService qrCodeService)
        {
            _db = db;
            _qrCodeService = qrCodeService;
        }

        public List<SelectListItem> TheLoaiSelectList = new List<SelectListItem>();

        // GET View Index
        public IActionResult Index()
        {
            LinkedList<InfoBook> lstSach = getDataSach();
            if(lstSach.Count <= 0)
            {
                TempData["message"] = "Dữ liệu trống";
                return View(lstSach);
            }
            return View(lstSach);
        }

        // Action tạo QR code cho sách
        [HttpPost]
        public async Task<IActionResult> TaoQrCode(int id)
        {
            try
            {
                var sach = await _db.Saches.FindAsync(id);
                if (sach == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy sách!" });
                }

                // Lấy base URL
                var baseUrl = $"{Request.Scheme}://{Request.Host}";
                
                // Xóa QR code cũ nếu có
                if (!string.IsNullOrEmpty(sach.QrCodePath))
                {
                    _qrCodeService.DeleteQrCodeFile(sach.QrCodePath);
                }

                // Tạo QR code mới
                var qrCodePath = await _qrCodeService.GenerateQrCodeForSachAsync(id, baseUrl);
                
                if (!string.IsNullOrEmpty(qrCodePath))
                {
                    // Cập nhật đường dẫn QR vào database
                    sach.QrCodePath = qrCodePath;
                    _db.Saches.Update(sach);
                    await _db.SaveChangesAsync();

                    return Json(new { success = true, qrCodePath = qrCodePath });
                }
                else
                {
                    return Json(new { success = false, message = "Không thể tạo QR code!" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }

        // Action xem QR code
        [HttpGet]
        public async Task<IActionResult> XemQrCode(int id)
        {
            try
            {
                var sach = await _db.Saches.FindAsync(id);
                if (sach == null)
                {
                    TempData["error"] = "Không tìm thấy sách!";
                    return RedirectToAction("Index");
                }

                ViewBag.PublicUrl = _qrCodeService.GetPublicSachUrl(id, $"{Request.Scheme}://{Request.Host}");
                return View(sach);
            }
            catch (Exception ex)
            {
                TempData["error"] = "Có lỗi xảy ra: " + ex.Message;
                return RedirectToAction("Index");
            }
        }

        // Action download QR code
        [HttpGet]
        public async Task<IActionResult> DownloadQrCode(int id)
        {
            try
            {
                var sach = await _db.Saches.FindAsync(id);
                if (sach == null || string.IsNullOrEmpty(sach.QrCodePath))
                {
                    return NotFound("QR code không tồn tại!");
                }

                var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", sach.QrCodePath.TrimStart('/'));
                if (!System.IO.File.Exists(filePath))
                {
                    return NotFound("File QR code không tồn tại!");
                }

                var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
                var fileName = $"QR_Sach_{sach.TenSach}_{DateTime.Now:yyyyMMdd}.png";
                
                return File(fileBytes, "image/png", fileName);
            }
            catch (Exception)
            {
                return BadRequest("Có lỗi xảy ra khi tải QR code!");
            }
        }

        // POST search sách
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SearchSach(string? searchInput)
        {
            // Danh sách lưu thông tin để hiện thị ra view
            LinkedList<InfoBook> lstSach = new LinkedList<InfoBook>();

            // Truy vấn lấy dữ liệu thông tin sách
            var dataSach = from s in _db.Saches
                           from tg in _db.TacGias
                           from tl in _db.TheLoais
                           where (s.ID_TacGia == tg.ID_TacGia && s.ID_TheLoai == tl.ID_TheLoai)
                           select new
                           {
                               sach = new Sach(s.ID_Sach, s.TenSach, s.GiaTien, s.SoLuong, s.UrlImg, s.NgayNhap),
                               tacGia = new TacGia(tg.ID_TacGia, tg.TenTacGia, tg.QuocGia),
                               theLoai = new TheLoai(tl.ID_TheLoai, tl.TenTheLoai)
                           };
            foreach (var item in dataSach)
            {
                // Nếu khớp với từ tìm kiếm thì thêm vào danh sách lstSach
                var isSearch = item.sach.ID_Sach.ToString() == searchInput
                                || item.sach.TenSach.ToUpper().Contains(searchInput.ToUpper());
                if(isSearch)
                {
                    InfoBook info = new InfoBook(item.sach, item.tacGia, item.theLoai);
                    lstSach.AddLast(info);
                }
            }

            if (lstSach.Count <= 0)
            {
                TempData["message"] = "Không tìm thấy thông tin sách";
                return View("Index", lstSach);
            }

            TempData["message"] = $"Tìm thấy {lstSach.Count()} kết quả";
            return View("Index", lstSach);
        }

        // Method get data thông tin sách để hiển thị lên trang Index
        public LinkedList<InfoBook> getDataSach()
        {
            LinkedList<InfoBook> lstSach = new LinkedList<InfoBook>();
            var dataSach = from s in _db.Saches
                           from tg in _db.TacGias
                           from tl in _db.TheLoais
                           where (s.ID_TacGia == tg.ID_TacGia && s.ID_TheLoai == tl.ID_TheLoai)
                           select new
                           {
                               sach = new Sach(s.ID_Sach, s.TenSach, s.GiaTien, s.SoLuong, s.UrlImg, s.NgayNhap) { QrCodePath = s.QrCodePath },
                               tacGia = new TacGia(tg.ID_TacGia, tg.TenTacGia, tg.QuocGia),
                               theLoai = new TheLoai(tl.ID_TheLoai, tl.TenTheLoai)
                           };

            foreach (var item in dataSach)
            {
                InfoBook infoBook = new InfoBook(item.sach, item.tacGia, item.theLoai);
                lstSach.AddLast(infoBook);
            }
            return lstSach;
        }

        // GET View Create
        public IActionResult Create(string TenSach, string TacGia, string NhaXuatBan, string NamXuatBan, string NgonNgu)
        {
            var theLoais = from tl in _db.TheLoais
                          select tl;

            foreach(var item in theLoais)
            {
                TheLoaiSelectList.Add(new SelectListItem { Text = item.TenTheLoai, Value = item.ID_TheLoai.ToString() });
            }

            InfoBook infoBook = new InfoBook
            {
                Sach = new Sach(),
                TacGia = new TacGia(),
                TheLoaiSelectList = TheLoaiSelectList
            };

            // Điền thông tin từ OCR nếu có
            if (!string.IsNullOrEmpty(TenSach))
            {
                infoBook.Sach.TenSach = TenSach;
            }
             if (!string.IsNullOrEmpty(TacGia))
            {
                infoBook.TacGia.TenTacGia = TacGia;
            }
             // Bạn có thể thêm các trường khác như Nhà xuất bản, Năm XB, ... nếu cần
             // infoBook.NhaXuatBan = NhaXuatBan; // Ví dụ
            
            return View(infoBook);
        }

        // POST Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(InfoBook infoBook, IFormFile? imageFile)
        {
            // Xử lý upload ảnh
            string imageUrl = "/Images/Books/default-book.jpg"; // Ảnh mặc định
            if (imageFile != null && imageFile.Length > 0)
            {
                // Kiểm tra định dạng file
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                var fileExtension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
                
                if (allowedExtensions.Contains(fileExtension))
                {
                    // Tạo tên file unique
                    var fileName = Guid.NewGuid().ToString() + fileExtension;
                    var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Images", "Books");
                    
                    // Tạo thư mục nếu chưa tồn tại
                    if (!Directory.Exists(uploadsPath))
                    {
                        Directory.CreateDirectory(uploadsPath);
                    }
                    
                    var filePath = Path.Combine(uploadsPath, fileName);
                    
                    // Lưu file
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await imageFile.CopyToAsync(fileStream);
                    }
                    
                    imageUrl = "/Images/Books/" + fileName;
                }
                else
                {
                    TempData["error"] = "Chỉ chấp nhận file ảnh có định dạng .jpg, .jpeg, .png, .gif";
                    return RedirectToAction("Create");
                }
            }

            int idTacGia;
            // Kiểm tra tác giả tồn tại trong csld chưa
            // True thì thêm sách mới
            // False thì thêm tác giả mới vào csdl sau đó thêm thông tin sách
            bool isTg = checkTacGia(infoBook.Sach.TacGia.TenTacGia, infoBook.Sach.TacGia.QuocGia);
            if (isTg)
            {
                idTacGia = selectIdTacGia(infoBook.Sach.TacGia.TenTacGia, infoBook.Sach.TacGia.QuocGia);
                Sach sach = new Sach();
                sach.TenSach = infoBook.Sach.TenSach.ToUpper();
                sach.GiaTien = infoBook.Sach.GiaTien;
                sach.SoLuong = infoBook.Sach.SoLuong;
                sach.UrlImg = imageUrl; // Sử dụng đường dẫn ảnh đã upload
                sach.NgayNhap = DateTime.Now;
                sach.ID_TacGia = idTacGia;
                sach.ID_TheLoai = infoBook.Sach.TheLoai.ID_TheLoai;
                // Thêm sách mới
                try
                {
                    await _db.Saches.AddAsync(sach);
                    await _db.SaveChangesAsync();
                    TempData["success"] = "Thêm sách mới thành công";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    TempData["error"] = ex.InnerException.Message;
                    return RedirectToAction("Index");
                }
            }
            else
            {
                bool isAddTacGia = addTacGia(infoBook.Sach.TacGia);
                if (isAddTacGia)
                {
                    idTacGia = selectIdTacGia(infoBook.Sach.TacGia.TenTacGia, infoBook.Sach.TacGia.QuocGia);
                    Sach sach = new Sach();
                    sach.TenSach = infoBook.Sach.TenSach.ToUpper();
                    sach.GiaTien = infoBook.Sach.GiaTien;
                    sach.SoLuong = infoBook.Sach.SoLuong;
                    sach.UrlImg = imageUrl; // Sử dụng đường dẫn ảnh đã upload
                    sach.NgayNhap = DateTime.Now;
                    sach.ID_TacGia = idTacGia;
                    sach.ID_TheLoai = infoBook.Sach.TheLoai.ID_TheLoai;
                    // Thêm sách mới
                    try
                    {
                        await _db.Saches.AddAsync(sach);
                        await _db.SaveChangesAsync();
                        TempData["success"] = "Thêm sách mới thành công";
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        TempData["error"] = ex.InnerException.Message;
                        return RedirectToAction("Index");
                    }
                }
            }

            return View(infoBook);
        }

        // Method tìm kiêm Id tác giả để thêm sách mới
        public int selectIdTacGia(string tenTacGia, string quocGia)
        {
            var tacGia = from tg in _db.TacGias
                         where tg.TenTacGia == tenTacGia && tg.QuocGia == quocGia
                         select tg.ID_TacGia;
            foreach(var tg in tacGia)
            {
                return tg;
            }
            return 0;
        }

        // Method kiểm tra tác giả có trong csdl hay chưa
        public bool checkTacGia(string tenTacGia, string quocGia)
        {
            var tacgia = from tg in _db.TacGias
                         where tg.TenTacGia.ToUpper() == tenTacGia.ToUpper() && tg.QuocGia.ToUpper() == quocGia.ToUpper()
                         select tg;
            if(tacgia.Count() > 0)
            {
                return true;
            }
            return false;
        }

        // Method thêm dữ liệu vào bảng tác giả trong trường hợp tác giả chưa tồn tại trong csdl
        public bool addTacGia(TacGia obj)
        {
            if (obj == null)
            {
                return false;
            } else
            {
                _db.Add(obj);
                if(_db.SaveChanges() > 0)
                {
                    return true;
                }
            }
            return false;
        }
        
        // Get View edit
        public IActionResult ViewEdit(int? id)
        {
            var dataSach = from s in _db.Saches
                           from tg in _db.TacGias
                           from tl in _db.TheLoais
                           where (s.ID_TacGia == tg.ID_TacGia && s.ID_TheLoai == tl.ID_TheLoai && s.ID_Sach == id)
                           select new
                           {
                               sach = new Sach(s.ID_Sach, s.TenSach, s.GiaTien, s.SoLuong, s.UrlImg, s.NgayNhap),
                               tacGia = new TacGia(tg.ID_TacGia, tg.TenTacGia, tg.QuocGia),
                               theLoai = new TheLoai(tl.ID_TheLoai, tl.TenTheLoai)
                           };

            var theLoais = from tl in _db.TheLoais
                           select tl;
            foreach (var item in theLoais)
            {
                TheLoaiSelectList.Add(new SelectListItem { Text = item.TenTheLoai, Value = item.ID_TheLoai.ToString() });
            }

            InfoBook info = new InfoBook();
            info.TheLoaiSelectList = TheLoaiSelectList;

            foreach (var item in dataSach)
            {
                info.Sach = item.sach;
                info.TacGia = item.tacGia;
                info.TheLoai = item.theLoai;
            }

            return View(info);
        }
        
        // Post Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPost(InfoBook info, IFormFile? imageFile) 
        {
            try
            {
                // Xử lý upload ảnh (nếu có ảnh mới)
                string imageUrl = info.Sach.UrlImg; // Giữ ảnh cũ nếu không upload ảnh mới
                if (imageFile != null && imageFile.Length > 0)
                {
                    // Kiểm tra định dạng file
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                    var fileExtension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
                    
                    if (allowedExtensions.Contains(fileExtension))
                    {
                        // Tạo tên file unique
                        var fileName = Guid.NewGuid().ToString() + fileExtension;
                        var uploadsPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Images", "Books");
                        
                        // Tạo thư mục nếu chưa tồn tại
                        if (!Directory.Exists(uploadsPath))
                        {
                            Directory.CreateDirectory(uploadsPath);
                        }
                        
                        var filePath = Path.Combine(uploadsPath, fileName);
                        
                        // Lưu file mới
                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await imageFile.CopyToAsync(fileStream);
                        }
                        
                        // Xóa ảnh cũ nếu có (trừ ảnh mặc định)
                        if (!string.IsNullOrEmpty(info.Sach.UrlImg) && 
                            !info.Sach.UrlImg.Contains("default-book.jpg") &&
                            info.Sach.UrlImg.StartsWith("/Images/Books/"))
                        {
                            var oldImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", info.Sach.UrlImg.TrimStart('/'));
                            if (System.IO.File.Exists(oldImagePath))
                            {
                                System.IO.File.Delete(oldImagePath);
                            }
                        }
                        
                        imageUrl = "/Images/Books/" + fileName;
                    }
                    else
                    {
                        TempData["error"] = "Chỉ chấp nhận file ảnh có định dạng .jpg, .jpeg, .png, .gif";
                        return RedirectToAction("ViewEdit", new { id = info.Sach.ID_Sach });
                    }
                }

                int idTacGia;
                // Kiểm tra tác giả tồn tại trong csld chưa
                // True thì sửa thông tin sách
                // False thì thêm tác giả mới vào csdl sau đó sửa thông tin sách
                bool isTacGia = checkTacGia(info.TacGia.TenTacGia, info.TacGia.QuocGia);
                if (isTacGia)
                {
                    // Lấy id của tác giả trong csdl
                    idTacGia = selectIdTacGia(info.TacGia.TenTacGia, info.TacGia.QuocGia);
                    Sach sach = info.Sach;
                    sach.TenSach = info.Sach.TenSach.ToUpper();
                    sach.UrlImg = imageUrl; // Sử dụng ảnh mới hoặc ảnh cũ
                    sach.ID_TacGia = idTacGia;
                    sach.ID_TheLoai = info.TheLoai.ID_TheLoai;
                    // Cập nhật csdl
                    try
                    {
                        _db.Saches.Update(sach);
                        await _db.SaveChangesAsync();
                        TempData["success"] = "Cập nhật thông tin sách thành công";
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        TempData["error"] = ex.InnerException.Message;
                        return RedirectToAction("Index");
                    }
                }
                else
                {
                    bool isAddTacGia = addTacGia(info.TacGia);
                    if (isAddTacGia)
                    {
                        idTacGia = selectIdTacGia(info.TacGia.TenTacGia, info.TacGia.QuocGia);
                        Sach sach = info.Sach;
                        sach.TenSach = info.Sach.TenSach.ToUpper();
                        sach.UrlImg = imageUrl; // Sử dụng ảnh mới hoặc ảnh cũ
                        sach.ID_TacGia = idTacGia;
                        sach.ID_TheLoai = info.TheLoai.ID_TheLoai;
                        // Sửa thông tin sách
                        try
                        {
                            _db.Saches.Update(sach);
                            await _db.SaveChangesAsync();
                            TempData["success"] = "Cập nhật thông tin sách thành công";
                            return RedirectToAction("Index");
                        }
                        catch (Exception ex)
                        {
                            TempData["error"] = ex.InnerException.Message;
                            return RedirectToAction("Index");
                        }
                    }
                }
            } catch(Exception ex)
            {
                TempData["error"] = ex.InnerException.Message;
                return RedirectToAction("Index");
            }
            return BadRequest();
        }

        // Get View Delete
        public IActionResult Delete(int? id)
        {
            var dataSach = from s in _db.Saches
                           from tg in _db.TacGias
                           from tl in _db.TheLoais
                           where (s.ID_TacGia == tg.ID_TacGia && s.ID_TheLoai == tl.ID_TheLoai && s.ID_Sach == id)
                           select new
                           {
                               sach = new Sach(s.ID_Sach, s.TenSach, s.GiaTien, s.SoLuong, s.UrlImg, s.NgayNhap),
                               tacGia = new TacGia(tg.ID_TacGia, tg.TenTacGia, tg.QuocGia),
                               theLoai = new TheLoai(tl.ID_TheLoai, tl.TenTheLoai)
                           };
            InfoBook info = new InfoBook();
             
            foreach (var item in dataSach)
            {
                info.Sach = item.sach;
                info.TacGia = item.tacGia;
                info.TheLoai = item.theLoai;
            }

            return View(info);
        }

        // Post Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeletePost(int? id)
        {
            try
            {
                var obj = _db.Saches.Find(id);
                if (obj == null) return NotFound();
                _db.Saches.Remove(obj);
                await _db.SaveChangesAsync();
                TempData["success"] = "Xóa sách thành công";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["error"] = ex.InnerException.Message;
                return RedirectToAction("Index");
            }
        }

        // GET View Details
        public IActionResult Details(int? id)
        {
            if (id == null || id == 0)
            {
                return NotFound();
            }

            var dataSach = from s in _db.Saches
                           from tg in _db.TacGias
                           from tl in _db.TheLoais
                           where (s.ID_TacGia == tg.ID_TacGia && s.ID_TheLoai == tl.ID_TheLoai && s.ID_Sach == id)
                           select new
                           {
                               sach = new Sach(s.ID_Sach, s.TenSach, s.GiaTien, s.SoLuong, s.UrlImg, s.NgayNhap),
                               tacGia = new TacGia(tg.ID_TacGia, tg.TenTacGia, tg.QuocGia),
                               theLoai = new TheLoai(tl.ID_TheLoai, tl.TenTheLoai)
                           };

            InfoBook info = new InfoBook();
            foreach (var item in dataSach)
            {
                info = new InfoBook(item.sach, item.tacGia, item.theLoai);
            }

            if (info.Sach == null)
            {
                return NotFound();
            }

            return View(info);
        }

        // API endpoint để lấy danh sách sách cho form mượn sách
        [HttpGet]
        public IActionResult GetBooksForBorrow()
        {
            var books = from s in _db.Saches
                       select new
                       {
                           id = s.ID_Sach,
                           tenSach = s.TenSach,
                           soLuong = s.SoLuong
                       };

            var bookList = books.ToList();
            return Json(bookList);
        }

        // API endpoint để lấy danh sách thẻ thư viện cho form mượn sách
        [HttpGet]
        public IActionResult GetLibraryCardsForBorrow()
        {
            var cards = from ttv in _db.TheThuViens
                       join dg in _db.DocGias on ttv.ID_The equals dg.ID_The
                       select new
                       {
                           id = ttv.ID_The,
                           tenDocGia = dg.TenDocGia,
                           ngayHetHan = ttv.NgayHetHan,
                           trangThai = ttv.NgayHetHan > DateTime.Now ? "Còn hạn" : "Hết hạn"
                       };

            var cardList = cards.ToList();
            return Json(cardList);
        }
    }
}
