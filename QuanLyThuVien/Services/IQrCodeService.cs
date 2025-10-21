namespace QuanLyThuVien.Services
{
    public interface IQrCodeService
    {
        /// <summary>
        /// Tạo QR code cho sách và lưu vào file
        /// </summary>
        /// <param name="sachId">ID của sách</param>
        /// <param name="baseUrl">URL gốc của website</param>
        /// <returns>Đường dẫn đến file QR code</returns>
        Task<string> GenerateQrCodeForSachAsync(int sachId, string baseUrl);
        
        /// <summary>
        /// Tạo QR code từ text và trả về byte array
        /// </summary>
        /// <param name="text">Nội dung QR code</param>
        /// <returns>Byte array của hình ảnh QR</returns>
        byte[] GenerateQrCodeBytes(string text);
        
        /// <summary>
        /// Xóa file QR code cũ khi cập nhật sách
        /// </summary>
        /// <param name="qrCodePath">Đường dẫn file QR cũ</param>
        void DeleteQrCodeFile(string qrCodePath);
        
        /// <summary>
        /// Lấy URL public để truy cập thông tin sách qua QR
        /// </summary>
        /// <param name="sachId">ID của sách</param>
        /// <param name="baseUrl">URL gốc của website</param>
        /// <returns>URL public</returns>
        string GetPublicSachUrl(int sachId, string baseUrl);
    }
} 