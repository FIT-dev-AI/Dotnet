using QRCoder;
using System.Drawing;
using System.Drawing.Imaging;

namespace QuanLyThuVien.Services
{
    public class QrCodeService : IQrCodeService
    {
        private readonly ILogger<QrCodeService> _logger;
        private readonly IWebHostEnvironment _environment;

        public QrCodeService(ILogger<QrCodeService> logger, IWebHostEnvironment environment)
        {
            _logger = logger;
            _environment = environment;
        }

        public async Task<string> GenerateQrCodeForSachAsync(int sachId, string baseUrl)
        {
            try
            {
                // Tạo URL public để truy cập thông tin sách
                var publicUrl = GetPublicSachUrl(sachId, baseUrl);
                
                // Tạo QR code
                var qrBytes = GenerateQrCodeBytes(publicUrl);
                
                // Tạo đường dẫn lưu file
                var qrCodesPath = Path.Combine(_environment.WebRootPath, "QrCodes");
                if (!Directory.Exists(qrCodesPath))
                {
                    Directory.CreateDirectory(qrCodesPath);
                }
                
                var fileName = $"sach_{sachId}_{DateTime.Now:yyyyMMddHHmmss}.png";
                var filePath = Path.Combine(qrCodesPath, fileName);
                
                // Lưu file
                await File.WriteAllBytesAsync(filePath, qrBytes);
                
                // Trả về đường dẫn web
                var webPath = $"/QrCodes/{fileName}";
                
                _logger.LogInformation($"Đã tạo QR code cho sách {sachId}: {webPath}");
                return webPath;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi tạo QR code cho sách {sachId}");
                return string.Empty;
            }
        }

        public byte[] GenerateQrCodeBytes(string text)
        {
            try
            {
                var qrGenerator = new QRCodeGenerator();
                var qrCodeData = qrGenerator.CreateQrCode(text, QRCodeGenerator.ECCLevel.Q);
                var qrCode = new BitmapByteQRCode(qrCodeData);
                return qrCode.GetGraphic(10);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi tạo QR code từ text: {text}");
                return Array.Empty<byte>();
            }
        }

        public void DeleteQrCodeFile(string qrCodePath)
        {
            try
            {
                if (string.IsNullOrEmpty(qrCodePath)) return;
                
                var physicalPath = Path.Combine(_environment.WebRootPath, qrCodePath.TrimStart('/'));
                if (File.Exists(physicalPath))
                {
                    File.Delete(physicalPath);
                    _logger.LogInformation($"Đã xóa file QR code: {qrCodePath}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi xóa file QR code: {qrCodePath}");
            }
        }

        public string GetPublicSachUrl(int sachId, string baseUrl)
        {
            // URL để độc giả truy cập thông tin sách qua QR code
            return $"{baseUrl.TrimEnd('/')}/Public/Sach/{sachId}";
        }
    }
} 