using QuanLyThuVien.Models;

namespace QuanLyThuVien.Services
{
    public interface IBookSearchService
    {
        /// <summary>
        /// Tìm kiếm sách từ ảnh bìa sách (Quick Book Search)
        /// </summary>
        /// <param name="imageFile">File ảnh bìa sách</param>
        /// <returns>Kết quả tìm kiếm với thông tin trạng thái</returns>
        Task<BookSearchResult> SearchBooksFromImageAsync(IFormFile imageFile);
        
        /// <summary>
        /// Tìm kiếm sách từ byte array của ảnh
        /// </summary>
        /// <param name="imageBytes">Byte array của ảnh</param>
        /// <param name="fileName">Tên file gốc (để lưu trữ)</param>
        /// <returns>Kết quả tìm kiếm với thông tin trạng thái</returns>
        Task<BookSearchResult> SearchBooksFromImageBytesAsync(byte[] imageBytes, string fileName);
        
        /// <summary>
        /// Tìm sách trong database dựa trên thông tin OCR
        /// </summary>
        /// <param name="ocrResult">Kết quả OCR</param>
        /// <returns>Danh sách sách khớp với điểm số</returns>
        Task<List<BookMatch>> FindMatchingBooksAsync(BookOcrResult ocrResult);
        
        /// <summary>
        /// Tính toán trạng thái của sách (Có sẵn, Đang mượn, Đặt chỗ)
        /// </summary>
        /// <param name="sachId">ID của sách</param>
        /// <returns>Trạng thái sách</returns>
        Task<BookStatus> CalculateBookStatusAsync(int sachId);
        
        /// <summary>
        /// Lấy thống kê nhanh của kho sách
        /// </summary>
        /// <returns>Thống kê số lượng sách</returns>
        Task<BookSearchStats> GetBookSearchStatsAsync();
    }
    
    /// <summary>
    /// Kết quả tìm kiếm sách từ ảnh
    /// </summary>
    public class BookSearchResult
    {
        public bool IsSuccess { get; set; } = false;
        public string ErrorMessage { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
        public BookOcrResult OcrResult { get; set; } = new BookOcrResult();
        public List<BookMatch> MatchingBooks { get; set; } = new List<BookMatch>();
        public double ProcessingTimeMs { get; set; } = 0;
        public string SearchId { get; set; } = string.Empty; // Để tracking
    }
    
    /// <summary>
    /// Thông tin sách khớp với điểm số
    /// </summary>
    public class BookMatch
    {
        public Sach Sach { get; set; } = new Sach();
        public TacGia TacGia { get; set; } = new TacGia();
        public TheLoai TheLoai { get; set; } = new TheLoai();
        public double MatchScore { get; set; } = 0; // Điểm khớp từ 0-100
        public string MatchReason { get; set; } = string.Empty; // Lý do khớp
        public BookStatus Status { get; set; } = new BookStatus();
        public bool IsExactMatch { get; set; } = false; // Khớp chính xác
    }
    
    /// <summary>
    /// Trạng thái sách trong thư viện
    /// </summary>
    public class BookStatus
    {
        public int TotalQuantity { get; set; } = 0;
        public int AvailableQuantity { get; set; } = 0;
        public int BorrowedQuantity { get; set; } = 0;
        public int ReservedQuantity { get; set; } = 0;
        public BookStatusType StatusType { get; set; } = BookStatusType.Unknown;
        public string StatusText { get; set; } = string.Empty;
        public string StatusCssClass { get; set; } = string.Empty;
        public string StatusIcon { get; set; } = string.Empty;
        public bool CanBorrow { get; set; } = false;
        public bool CanReserve { get; set; } = false;
    }
    
    /// <summary>
    /// Loại trạng thái sách
    /// </summary>
    public enum BookStatusType
    {
        Unknown = 0,
        Available = 1,       // Có sẵn
        LowStock = 2,        // Sắp hết (≤ 5 cuốn)
        Borrowed = 3,        // Đang mượn hết
        Reserved = 4,        // Đặt chỗ
        OutOfStock = 5       // Hết hàng
    }
    
    /// <summary>
    /// Thống kê kho sách
    /// </summary>
    public class BookSearchStats
    {
        public int TotalBooks { get; set; } = 0;
        public int AvailableBooks { get; set; } = 0;
        public int BorrowedBooks { get; set; } = 0;
        public int LowStockBooks { get; set; } = 0;
        public int OutOfStockBooks { get; set; } = 0;
        public List<string> PopularAuthors { get; set; } = new List<string>();
        public List<string> PopularGenres { get; set; } = new List<string>();
    }
} 