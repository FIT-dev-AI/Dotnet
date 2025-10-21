namespace QuanLyThuVien.Services
{
    public interface IOcrService
    {
        /// <summary>
        /// Trích xuất text từ hình ảnh
        /// </summary>
        /// <param name="imagePath">Đường dẫn đến file ảnh</param>
        /// <returns>Text được trích xuất</returns>
        Task<string> ExtractTextFromImageAsync(string imagePath);
        
        /// <summary>
        /// Trích xuất text từ byte array của ảnh
        /// </summary>
        /// <param name="imageBytes">Byte array của ảnh</param>
        /// <returns>Text được trích xuất</returns>
        Task<string> ExtractTextFromImageBytesAsync(byte[] imageBytes);
        
        /// <summary>
        /// Phân tích text để tìm thông tin sách (tên sách, tác giả)
        /// </summary>
        /// <param name="extractedText">Text đã trích xuất từ OCR</param>
        /// <returns>Thông tin sách được phân tích</returns>
        BookOcrResult AnalyzeBookInformation(string extractedText);
        
        /// <summary>
        /// Xử lý và làm sạch ảnh trước khi OCR để tăng độ chính xác
        /// </summary>
        /// <param name="imagePath">Đường dẫn ảnh gốc</param>
        /// <returns>Đường dẫn ảnh đã xử lý</returns>
        Task<string> PreprocessImageAsync(string imagePath);
        
        /// <summary>
        /// Kiểm tra định dạng file ảnh có được hỗ trợ không
        /// </summary>
        /// <param name="fileName">Tên file</param>
        /// <returns>True nếu được hỗ trợ</returns>
        bool IsSupportedImageFormat(string fileName);
    }
    
    /// <summary>
    /// Kết quả phân tích OCR cho thông tin sách
    /// </summary>
    public class BookOcrResult
    {
        public string TenSach { get; set; } = string.Empty;
        public string TacGia { get; set; } = string.Empty;
        public string NhaXuatBan { get; set; } = string.Empty;
        public string NamXuatBan { get; set; } = string.Empty;
        public string NgonNgu { get; set; } = string.Empty;
        public string RawText { get; set; } = string.Empty;
        public string ImagePath { get; set; } = string.Empty;
        public double ConfidenceScore { get; set; } = 0.0;
        public List<string> PossibleTitles { get; set; } = new List<string>();
        public List<string> PossibleAuthors { get; set; } = new List<string>();
        public bool IsSuccess { get; set; } = false;
        public string ErrorMessage { get; set; } = string.Empty;
    }
} 