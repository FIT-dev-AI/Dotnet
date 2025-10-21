using QuanLyThuVien.Data;
using QuanLyThuVien.Models;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace QuanLyThuVien.Services
{
    public class BookSearchService : IBookSearchService
    {
        private readonly ApplicationDbContext _db;
        private readonly IOcrService _ocrService;
        private readonly ILogger<BookSearchService> _logger;
        private readonly IWebHostEnvironment _environment;

        public BookSearchService(
            ApplicationDbContext db,
            IOcrService ocrService, 
            ILogger<BookSearchService> logger,
            IWebHostEnvironment environment)
        {
            _db = db;
            _ocrService = ocrService;
            _logger = logger;
            _environment = environment;
        }

        public async Task<BookSearchResult> SearchBooksFromImageAsync(IFormFile imageFile)
        {
            var result = new BookSearchResult
            {
                SearchId = Guid.NewGuid().ToString("N")[..8]
            };
            
            var stopwatch = Stopwatch.StartNew();
            
            try
            {
                if (imageFile == null || imageFile.Length == 0)
                {
                    result.ErrorMessage = "Vui lòng chọn một file ảnh hợp lệ";
                    return result;
                }

                if (!_ocrService.IsSupportedImageFormat(imageFile.FileName))
                {
                    result.ErrorMessage = "Định dạng file không được hỗ trợ. Vui lòng chọn file JPG, PNG, BMP hoặc TIFF";
                    return result;
                }

                if (imageFile.Length > 10 * 1024 * 1024)
                {
                    result.ErrorMessage = "File ảnh quá lớn. Vui lòng chọn file nhỏ hơn 10MB";
                    return result;
                }

                // Tạo thư mục lưu trữ nếu chưa có
                var uploadsFolder = Path.Combine(_environment.WebRootPath, "BookSearchUploads");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // Lưu file ảnh
                var fileName = $"search_{DateTime.Now:yyyyMMddHHmmss}_{result.SearchId}_{Path.GetFileName(imageFile.FileName)}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                result.ImagePath = $"/BookSearchUploads/{fileName}";
                _logger.LogInformation($"[{result.SearchId}] Đã lưu ảnh tìm kiếm: {filePath}");

                // Chuyển đổi sang byte array để xử lý
                var imageBytes = await File.ReadAllBytesAsync(filePath);
                var searchResult = await SearchBooksFromImageBytesAsync(imageBytes, fileName);
                
                // Copy kết quả
                result.IsSuccess = searchResult.IsSuccess;
                result.ErrorMessage = searchResult.ErrorMessage;
                result.OcrResult = searchResult.OcrResult;
                result.MatchingBooks = searchResult.MatchingBooks;
                
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[{result.SearchId}] Lỗi khi tìm kiếm sách từ ảnh");
                result.ErrorMessage = "Có lỗi xảy ra khi xử lý ảnh. Vui lòng thử lại";
                return result;
            }
            finally
            {
                stopwatch.Stop();
                result.ProcessingTimeMs = stopwatch.ElapsedMilliseconds;
                _logger.LogInformation($"[{result.SearchId}] Hoàn thành tìm kiếm trong {result.ProcessingTimeMs}ms");
            }
        }

        public async Task<BookSearchResult> SearchBooksFromImageBytesAsync(byte[] imageBytes, string fileName)
        {
            var result = new BookSearchResult
            {
                SearchId = fileName.Contains("_") ? fileName.Split('_')[2] : Guid.NewGuid().ToString("N")[..8]
            };

            try
            {
                _logger.LogInformation($"[{result.SearchId}] Bắt đầu OCR từ byte array");

                // Thực hiện OCR
                var extractedText = await _ocrService.ExtractTextFromImageBytesAsync(imageBytes);
                result.OcrResult = _ocrService.AnalyzeBookInformation(extractedText);

                _logger.LogInformation($"[{result.SearchId}] OCR hoàn thành - Confidence: {result.OcrResult.ConfidenceScore:F1}%");
                _logger.LogInformation($"[{result.SearchId}] Tên sách phát hiện: '{result.OcrResult.TenSach}'");
                _logger.LogInformation($"[{result.SearchId}] Tác giả phát hiện: '{result.OcrResult.TacGia}'");

                if (result.OcrResult.IsSuccess)
                {
                    // Tìm sách khớp trong database
                    result.MatchingBooks = await FindMatchingBooksAsync(result.OcrResult);
                    
                    _logger.LogInformation($"[{result.SearchId}] Tìm thấy {result.MatchingBooks.Count} sách khớp");
                    
                    result.IsSuccess = true;
                    if (!result.MatchingBooks.Any())
                    {
                        result.ErrorMessage = "Không tìm thấy sách nào khớp trong thư viện";
                    }
                }
                else
                {
                    result.ErrorMessage = result.OcrResult.ErrorMessage;
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"[{result.SearchId}] Lỗi khi xử lý OCR và tìm kiếm");
                result.ErrorMessage = "Có lỗi xảy ra khi phân tích ảnh";
                return result;
            }
        }

        public async Task<List<BookMatch>> FindMatchingBooksAsync(BookOcrResult ocrResult)
        {
            var matches = new List<BookMatch>();

            try
            {
                // Lấy tất cả sách từ database với thông tin liên quan
                var allBooks = await _db.Saches
                    .Include(s => s.TacGia)
                    .Include(s => s.TheLoai)
                    .ToListAsync();

                var searchTerms = new List<string>();
                
                // Thêm tên sách và các gợi ý
                if (!string.IsNullOrEmpty(ocrResult.TenSach))
                {
                    searchTerms.Add(ocrResult.TenSach);
                }
                searchTerms.AddRange(ocrResult.PossibleTitles);

                // Thêm tác giả và các gợi ý
                if (!string.IsNullOrEmpty(ocrResult.TacGia))
                {
                    searchTerms.Add(ocrResult.TacGia);
                }
                searchTerms.AddRange(ocrResult.PossibleAuthors);

                _logger.LogInformation($"Tìm kiếm với {searchTerms.Count} từ khóa: {string.Join(", ", searchTerms.Take(5))}");

                foreach (var book in allBooks)
                {
                    var matchScore = await CalculateMatchScore(book, ocrResult, searchTerms);
                    
                    if (matchScore > 20) // Ngưỡng tối thiểu để coi là khớp
                    {
                        var bookStatus = await CalculateBookStatusAsync(book.ID_Sach);
                        
                        var match = new BookMatch
                        {
                            Sach = book,
                            TacGia = book.TacGia ?? new TacGia(),
                            TheLoai = book.TheLoai ?? new TheLoai(),
                            MatchScore = matchScore,
                            MatchReason = GetMatchReason(book, ocrResult, searchTerms),
                            Status = bookStatus,
                            IsExactMatch = matchScore >= 90
                        };
                        
                        matches.Add(match);
                    }
                }

                // Sắp xếp theo điểm khớp giảm dần
                matches = matches.OrderByDescending(m => m.MatchScore).Take(10).ToList();

                _logger.LogInformation($"Tìm thấy {matches.Count} sách khớp với điểm từ {matches.LastOrDefault()?.MatchScore:F1} đến {matches.FirstOrDefault()?.MatchScore:F1}");

                return matches;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tìm sách khớp");
                return matches;
            }
        }

        public async Task<BookStatus> CalculateBookStatusAsync(int sachId)
        {
            var status = new BookStatus();

            try
            {
                var sach = await _db.Saches.FindAsync(sachId);
                if (sach == null) return status;

                status.TotalQuantity = sach.SoLuong;

                // Tính số lượng đang mượn
                status.BorrowedQuantity = await _db.CTPhieuMuon
                    .Where(ct => ct.ID_Sach == sachId && ct.TrangThai == TrangThaiCTPhieuMuon.DangMuon)
                    .CountAsync();

                // Tính số lượng đặt chỗ (từ YeuCauMuonSach)
                status.ReservedQuantity = await _db.YeuCauMuonSaches
                    .Where(yc => yc.ID_Sach == sachId && yc.TrangThai == TrangThaiYeuCauMuon.ChoDuyet)
                    .CountAsync();

                status.AvailableQuantity = Math.Max(0, status.TotalQuantity - status.BorrowedQuantity - status.ReservedQuantity);

                // Xác định trạng thái
                if (status.AvailableQuantity == 0)
                {
                    if (status.TotalQuantity == 0)
                    {
                        status.StatusType = BookStatusType.OutOfStock;
                        status.StatusText = "Hết hàng";
                        status.StatusCssClass = "badge bg-secondary";
                        status.StatusIcon = "bi-x-circle";
                    }
                    else
                    {
                        status.StatusType = BookStatusType.Borrowed;
                        status.StatusText = "Đang mượn hết";
                        status.StatusCssClass = "badge bg-warning";
                        status.StatusIcon = "bi-clock";
                    }
                }
                else if (status.AvailableQuantity <= 5)
                {
                    status.StatusType = BookStatusType.LowStock;
                    status.StatusText = $"Còn {status.AvailableQuantity} cuốn";
                    status.StatusCssClass = "badge bg-warning";
                    status.StatusIcon = "bi-exclamation-triangle";
                }
                else
                {
                    status.StatusType = BookStatusType.Available;
                    status.StatusText = $"Có sẵn ({status.AvailableQuantity} cuốn)";
                    status.StatusCssClass = "badge bg-success";
                    status.StatusIcon = "bi-check-circle";
                }

                status.CanBorrow = status.AvailableQuantity > 0;
                status.CanReserve = status.AvailableQuantity == 0 && status.TotalQuantity > 0;

                return status;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi tính trạng thái sách ID {sachId}");
                return status;
            }
        }

        public async Task<BookSearchStats> GetBookSearchStatsAsync()
        {
            var stats = new BookSearchStats();

            try
            {
                stats.TotalBooks = await _db.Saches.CountAsync();
                stats.AvailableBooks = await _db.Saches.Where(s => s.SoLuong > 0).CountAsync();
                stats.OutOfStockBooks = await _db.Saches.Where(s => s.SoLuong == 0).CountAsync();
                stats.LowStockBooks = await _db.Saches.Where(s => s.SoLuong > 0 && s.SoLuong <= 5).CountAsync();

                // Lấy tác giả phổ biến
                stats.PopularAuthors = await _db.TacGias
                    .OrderByDescending(tg => _db.Saches.Count(s => s.ID_TacGia == tg.ID_TacGia))
                    .Take(5)
                    .Select(tg => tg.TenTacGia)
                    .ToListAsync();

                // Lấy thể loại phổ biến
                stats.PopularGenres = await _db.TheLoais
                    .OrderByDescending(tl => _db.Saches.Count(s => s.ID_TheLoai == tl.ID_TheLoai))
                    .Take(5)
                    .Select(tl => tl.TenTheLoai)
                    .ToListAsync();

                return stats;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thống kê kho sách");
                return stats;
            }
        }

        #region Private Methods

        private async Task<double> CalculateMatchScore(Sach book, BookOcrResult ocrResult, List<string> searchTerms)
        {
            double score = 0;

            try
            {
                // Điểm khớp tên sách (trọng số cao nhất: 60%)
                var titleScore = CalculateTextSimilarity(book.TenSach, ocrResult.TenSach) * 0.6;
                score += titleScore;

                // Điểm khớp tác giả (trọng số: 30%)
                if (book.TacGia != null)
                {
                    var authorScore = CalculateTextSimilarity(book.TacGia.TenTacGia, ocrResult.TacGia) * 0.3;
                    score += authorScore;
                }

                // Điểm khớp với các gợi ý khác (trọng số: 10%)
                foreach (var term in searchTerms.Take(5))
                {
                    if (!string.IsNullOrEmpty(term))
                    {
                        var termTitleScore = CalculateTextSimilarity(book.TenSach, term) * 0.05;
                        var termAuthorScore = book.TacGia != null ? CalculateTextSimilarity(book.TacGia.TenTacGia, term) * 0.05 : 0;
                        score += Math.Max(termTitleScore, termAuthorScore);
                    }
                }

                return Math.Min(100, score * 100); // Chuyển về thang điểm 100
            }
            catch
            {
                return 0;
            }
        }

        private double CalculateTextSimilarity(string text1, string text2)
        {
            if (string.IsNullOrEmpty(text1) || string.IsNullOrEmpty(text2))
                return 0;

            // Chuẩn hóa text
            text1 = NormalizeText(text1);
            text2 = NormalizeText(text2);

            // Kiểm tra khớp chính xác
            if (text1.Equals(text2, StringComparison.OrdinalIgnoreCase))
                return 1.0;

            // Kiểm tra chứa chuỗi con
            if (text1.Contains(text2, StringComparison.OrdinalIgnoreCase) || 
                text2.Contains(text1, StringComparison.OrdinalIgnoreCase))
                return 0.8;

            // Tính Jaccard similarity với n-grams
            var words1 = text1.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
            var words2 = text2.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

            var intersection = words1.Intersect(words2).Count();
            var union = words1.Union(words2).Count();

            return union > 0 ? (double)intersection / union : 0;
        }

        private string NormalizeText(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            // Loại bỏ dấu, ký tự đặc biệt, chuyển thành chữ thường
            text = text.ToLowerInvariant();
            text = Regex.Replace(text, @"[^\w\s]", " ");
            text = Regex.Replace(text, @"\s+", " ");
            return text.Trim();
        }

        private string GetMatchReason(Sach book, BookOcrResult ocrResult, List<string> searchTerms)
        {
            var reasons = new List<string>();

            if (!string.IsNullOrEmpty(ocrResult.TenSach) && 
                book.TenSach.Contains(ocrResult.TenSach, StringComparison.OrdinalIgnoreCase))
            {
                reasons.Add("Khớp tên sách");
            }

            if (!string.IsNullOrEmpty(ocrResult.TacGia) && book.TacGia != null &&
                book.TacGia.TenTacGia.Contains(ocrResult.TacGia, StringComparison.OrdinalIgnoreCase))
            {
                reasons.Add("Khớp tác giả");
            }

            if (!reasons.Any())
            {
                reasons.Add("Khớp một phần");
            }

            return string.Join(", ", reasons);
        }

        #endregion
    }
} 