using Microsoft.AspNetCore.Mvc;
using QuanLyThuVien.Services;
using QuanLyThuVien.Controllers;

namespace QuanLyThuVien.Controllers
{
    public class BookSearchController : Controller
    {
        private readonly IBookSearchService _bookSearchService;
        private readonly ILogger<BookSearchController> _logger;

        public BookSearchController(IBookSearchService bookSearchService, ILogger<BookSearchController> logger)
        {
            _bookSearchService = bookSearchService;
            _logger = logger;
        }

        /// <summary>
        /// Trang Quick Book Search - dành cho độc giả
        /// </summary>
        public async Task<IActionResult> Index()
        {
            // Kiểm tra quyền truy cập - chỉ cho phép độc giả
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return RedirectToAction("Index", "Login");
            }

            ViewBag.Title = "Tìm kiếm sách bằng ảnh";
            
            // Lấy thống kê kho sách để hiển thị
            try
            {
                var stats = await _bookSearchService.GetBookSearchStatsAsync();
                ViewBag.BookStats = stats;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thống kê kho sách");
                ViewBag.BookStats = new BookSearchStats();
            }

            return View(new BookSearchResult());
        }

        /// <summary>
        /// Xử lý tìm kiếm sách từ ảnh bìa (AJAX)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SearchFromImage(IFormFile imageFile)
        {
            try
            {
                if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
                {
                    return Json(new { success = false, message = "Không có quyền truy cập" });
                }

                if (imageFile == null || imageFile.Length == 0)
                {
                    return Json(new { success = false, message = "Vui lòng chọn một file ảnh hợp lệ" });
                }

                _logger.LogInformation($"Bắt đầu tìm kiếm sách từ ảnh: {imageFile.FileName} ({imageFile.Length} bytes)");

                var result = await _bookSearchService.SearchBooksFromImageAsync(imageFile);

                if (result.IsSuccess)
                {
                    var response = new
                    {
                        success = true,
                        searchId = result.SearchId,
                        imagePath = result.ImagePath,
                        processingTime = result.ProcessingTimeMs,
                        ocrResult = new
                        {
                            tenSach = result.OcrResult.TenSach,
                            tacGia = result.OcrResult.TacGia,
                            nhaXuatBan = result.OcrResult.NhaXuatBan,
                            confidence = result.OcrResult.ConfidenceScore,
                            possibleTitles = result.OcrResult.PossibleTitles,
                            possibleAuthors = result.OcrResult.PossibleAuthors
                        },
                        matchingBooks = result.MatchingBooks.Select(m => new
                        {
                            sach = new
                            {
                                id = m.Sach.ID_Sach,
                                tenSach = m.Sach.TenSach,
                                giaTien = m.Sach.GiaTien,
                                urlImg = m.Sach.UrlImg
                            },
                            tacGia = m.TacGia.TenTacGia,
                            theLoai = m.TheLoai.TenTheLoai,
                            matchScore = m.MatchScore,
                            matchReason = m.MatchReason,
                            isExactMatch = m.IsExactMatch,
                            status = new
                            {
                                statusText = m.Status.StatusText,
                                statusCssClass = m.Status.StatusCssClass,
                                statusIcon = m.Status.StatusIcon,
                                availableQuantity = m.Status.AvailableQuantity,
                                totalQuantity = m.Status.TotalQuantity,
                                canBorrow = m.Status.CanBorrow,
                                canReserve = m.Status.CanReserve
                            }
                        }).ToList(),
                        message = result.MatchingBooks.Any() 
                            ? $"Tìm thấy {result.MatchingBooks.Count} sách khớp"
                            : "Không tìm thấy sách nào khớp trong thư viện"
                    };

                    _logger.LogInformation($"[{result.SearchId}] Hoàn thành tìm kiếm: {result.MatchingBooks.Count} kết quả");
                    return Json(response);
                }
                else
                {
                    _logger.LogWarning($"Tìm kiếm thất bại: {result.ErrorMessage}");
                    return Json(new
                    {
                        success = false,
                        message = result.ErrorMessage,
                        searchId = result.SearchId,
                        processingTime = result.ProcessingTimeMs
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xử lý tìm kiếm sách từ ảnh");
                return Json(new
                {
                    success = false,
                    message = "Có lỗi xảy ra khi xử lý ảnh. Vui lòng thử lại"
                });
            }
        }

        /// <summary>
        /// Xem chi tiết sách từ kết quả tìm kiếm
        /// </summary>
        public IActionResult ViewBookDetail(int id)
        {
            if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
            {
                return RedirectToAction("Index", "Login");
            }

            return RedirectToAction("ChiTietSach", "DocGia", new { id = id });
        }

        /// <summary>
        /// Tạo yêu cầu mượn sách từ kết quả tìm kiếm
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> CreateBorrowRequest(int sachId, string searchId)
        {
            try
            {
                if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
                {
                    return Json(new { success = false, message = "Không có quyền truy cập" });
                }

                // Kiểm tra trạng thái sách
                var bookStatus = await _bookSearchService.CalculateBookStatusAsync(sachId);
                
                if (!bookStatus.CanBorrow && !bookStatus.CanReserve)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Sách này hiện không thể mượn hoặc đặt chỗ"
                    });
                }

                _logger.LogInformation($"[{searchId}] Tạo yêu cầu mượn sách ID {sachId} từ user {LoginController.layout.TenDangNhap}");

                // Redirect đến trang yêu cầu mượn sách với thông tin sách
                return Json(new
                {
                    success = true,
                    redirectUrl = Url.Action("YeuCauMuonSach", "DocGia", new { sachId = sachId })
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo yêu cầu mượn sách");
                return Json(new
                {
                    success = false,
                    message = "Có lỗi xảy ra khi tạo yêu cầu mượn sách"
                });
            }
        }

        /// <summary>
        /// Xóa ảnh đã upload
        /// </summary>
        [HttpPost]
        public IActionResult DeleteSearchImage(string imagePath)
        {
            try
            {
                if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
                {
                    return Json(new { success = false, message = "Không có quyền truy cập" });
                }

                if (string.IsNullOrEmpty(imagePath))
                {
                    return Json(new { success = false, message = "Đường dẫn ảnh không hợp lệ" });
                }

                var physicalPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", imagePath.TrimStart('/'));
                
                if (System.IO.File.Exists(physicalPath))
                {
                    System.IO.File.Delete(physicalPath);
                    _logger.LogInformation($"Đã xóa ảnh tìm kiếm: {physicalPath}");
                    return Json(new { success = true, message = "Đã xóa ảnh" });
                }

                return Json(new { success = false, message = "Ảnh không tồn tại" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa ảnh tìm kiếm");
                return Json(new { success = false, message = "Có lỗi xảy ra khi xóa ảnh" });
            }
        }

        /// <summary>
        /// Lấy thống kê kho sách (API)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetBookStats()
        {
            try
            {
                if (LoginController.layout == null || LoginController.layout.VaiTro != "Độc giả")
                {
                    return Json(new { success = false, message = "Không có quyền truy cập" });
                }

                var stats = await _bookSearchService.GetBookSearchStatsAsync();
                return Json(new
                {
                    success = true,
                    stats = new
                    {
                        totalBooks = stats.TotalBooks,
                        availableBooks = stats.AvailableBooks,
                        borrowedBooks = stats.BorrowedBooks,
                        lowStockBooks = stats.LowStockBooks,
                        outOfStockBooks = stats.OutOfStockBooks,
                        popularAuthors = stats.PopularAuthors,
                        popularGenres = stats.PopularGenres
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thống kê kho sách");
                return Json(new { success = false, message = "Có lỗi xảy ra" });
            }
        }
    }
} 