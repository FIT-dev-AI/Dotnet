using Microsoft.AspNetCore.Mvc;
using QuanLyThuVien.Services;
using QuanLyThuVien.Models;

namespace QuanLyThuVien.Controllers
{
    public class OcrController : Controller
    {
        private readonly IOcrService _ocrService;
        private readonly ILogger<OcrController> _logger;
        private readonly IWebHostEnvironment _environment;

        public OcrController(IOcrService ocrService, ILogger<OcrController> logger, IWebHostEnvironment environment)
        {
            _ocrService = ocrService;
            _logger = logger;
            _environment = environment;
        }

        /// <summary>
        /// Trang OCR - cho phép tải ảnh và trích xuất thông tin sách
        /// </summary>
        public IActionResult Index()
        {
            ViewBag.Title = "Trích xuất thông tin sách từ ảnh";
            return View(new BookOcrResult());
        }

        /// <summary>
        /// Xử lý upload ảnh và thực hiện OCR
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> UploadAndProcessImage(IFormFile imageFile)
        {
            try
            {
                if (imageFile == null || imageFile.Length == 0)
                {
                    TempData["ErrorMessage"] = "Vui lòng chọn một file ảnh hợp lệ";
                    return View("Index", new BookOcrResult());
                }

                // Kiểm tra định dạng file
                if (!_ocrService.IsSupportedImageFormat(imageFile.FileName))
                {
                    TempData["ErrorMessage"] = "Định dạng file không được hỗ trợ. Vui lòng chọn file JPG, PNG, BMP hoặc TIFF";
                    return View("Index", new BookOcrResult());
                }

                // Kiểm tra kích thước file (tối đa 10MB)
                if (imageFile.Length > 10 * 1024 * 1024)
                {
                    TempData["ErrorMessage"] = "File ảnh quá lớn. Vui lòng chọn file nhỏ hơn 10MB";
                    return View("Index", new BookOcrResult());
                }

                // Tạo thư mục lưu trữ nếu chưa có
                var uploadsFolder = Path.Combine(_environment.WebRootPath, "OcrUploads");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // Lưu file ảnh
                var fileName = $"ocr_{DateTime.Now:yyyyMMddHHmmss}_{Path.GetFileName(imageFile.FileName)}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                _logger.LogInformation($"Đã lưu file ảnh: {filePath}");

                // Xử lý ảnh trước khi OCR
                var processedImagePath = await _ocrService.PreprocessImageAsync(filePath);

                // Thực hiện OCR
                var extractedText = await _ocrService.ExtractTextFromImageAsync(processedImagePath);
                _logger.LogInformation($"Text trích xuất được: {extractedText}");

                // Phân tích thông tin sách
                var ocrResult = _ocrService.AnalyzeBookInformation(extractedText);

                // Lưu đường dẫn ảnh để hiển thị
                ocrResult.ImagePath = $"/OcrUploads/{fileName}";

                if (ocrResult.IsSuccess)
                {
                    TempData["SuccessMessage"] = $"Đã trích xuất thông tin thành công! Độ chính xác: {ocrResult.ConfidenceScore:F1}%";
                }
                else
                {
                    TempData["WarningMessage"] = "Không thể trích xuất đầy đủ thông tin từ ảnh. Vui lòng kiểm tra và điều chỉnh thông tin";
                }

                // Dọn dẹp file tạm
                try
                {
                    if (System.IO.File.Exists(processedImagePath) && processedImagePath != filePath)
                    {
                        System.IO.File.Delete(processedImagePath);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Không thể xóa file tạm: {FilePath}", processedImagePath);
                }

                return View("Index", ocrResult);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xử lý OCR");
                TempData["ErrorMessage"] = "Có lỗi xảy ra khi xử lý ảnh. Vui lòng thử lại";
                return View("Index", new BookOcrResult());
            }
        }

        /// <summary>
        /// API endpoint để thực hiện OCR qua AJAX
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> ProcessImageAjax(IFormFile imageFile)
        {
            try
            {
                if (imageFile == null || imageFile.Length == 0)
                {
                    return Json(new { success = false, message = "Không có file ảnh được upload" });
                }

                if (!_ocrService.IsSupportedImageFormat(imageFile.FileName))
                {
                    return Json(new { success = false, message = "Định dạng file không được hỗ trợ" });
                }

                if (imageFile.Length > 10 * 1024 * 1024)
                {
                    return Json(new { success = false, message = "File ảnh quá lớn (>10MB)" });
                }

                // Chuyển file thành byte array
                using (var memoryStream = new MemoryStream())
                {
                    await imageFile.CopyToAsync(memoryStream);
                    var imageBytes = memoryStream.ToArray();

                    // Thực hiện OCR
                    var extractedText = await _ocrService.ExtractTextFromImageBytesAsync(imageBytes);
                    var ocrResult = _ocrService.AnalyzeBookInformation(extractedText);

                    return Json(new
                    {
                        success = ocrResult.IsSuccess,
                        tenSach = ocrResult.TenSach,
                        tacGia = ocrResult.TacGia,
                        nhaXuatBan = ocrResult.NhaXuatBan,
                        namXuatBan = ocrResult.NamXuatBan,
                        ngonNgu = ocrResult.NgonNgu,
                        confidence = ocrResult.ConfidenceScore,
                        possibleTitles = ocrResult.PossibleTitles,
                        possibleAuthors = ocrResult.PossibleAuthors,
                        rawText = ocrResult.RawText,
                        message = ocrResult.IsSuccess ? "Thành công" : ocrResult.ErrorMessage
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xử lý OCR qua AJAX");
                return Json(new { success = false, message = "Có lỗi xảy ra khi xử lý ảnh" });
            }
        }

        /// <summary>
        /// Xóa file ảnh đã upload
        /// </summary>
        [HttpPost]
        public IActionResult DeleteUploadedImage(string fileName)
        {
            try
            {
                if (string.IsNullOrEmpty(fileName))
                {
                    return Json(new { success = false, message = "Tên file không hợp lệ" });
                }

                var filePath = Path.Combine(_environment.WebRootPath, "OcrUploads", fileName);
                
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                    _logger.LogInformation($"Đã xóa file: {filePath}");
                    return Json(new { success = true, message = "Đã xóa file ảnh" });
                }

                return Json(new { success = false, message = "File không tồn tại" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa file ảnh: {FileName}", fileName);
                return Json(new { success = false, message = "Có lỗi xảy ra khi xóa file" });
            }
        }

        /// <summary>
        /// Dọn dẹp các file ảnh cũ (quá 24 giờ)
        /// </summary>
        [HttpPost]
        public IActionResult CleanOldFiles()
        {
            try
            {
                var uploadsFolder = Path.Combine(_environment.WebRootPath, "OcrUploads");
                if (!Directory.Exists(uploadsFolder))
                {
                    return Json(new { success = true, message = "Thư mục không tồn tại" });
                }

                var files = Directory.GetFiles(uploadsFolder);
                var deletedCount = 0;
                var cutoffTime = DateTime.Now.AddHours(-24);

                foreach (var file in files)
                {
                    var fileInfo = new FileInfo(file);
                    if (fileInfo.CreationTime < cutoffTime)
                    {
                        System.IO.File.Delete(file);
                        deletedCount++;
                    }
                }

                _logger.LogInformation($"Đã dọn dẹp {deletedCount} file ảnh cũ");
                return Json(new { success = true, message = $"Đã dọn dẹp {deletedCount} file cũ" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi dọn dẹp file cũ");
                return Json(new { success = false, message = "Có lỗi xảy ra khi dọn dẹp" });
            }
        }
    }
} 