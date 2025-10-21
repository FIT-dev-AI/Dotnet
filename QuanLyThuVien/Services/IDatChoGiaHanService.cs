using QuanLyThuVien.Models;

namespace QuanLyThuVien.Services
{
    public interface IDatChoGiaHanService
    {
        // === QUẢN LÝ ĐẶT CHỖ ===
        Task<bool> DatChoSachAsync(int idDocGia, int idSach, string? ghiChu = null);
        Task<bool> HuyDatChoAsync(int idDatCho, int idDocGia);
        Task<List<DatCho>> GetDanhSachDatChoByDocGiaAsync(int idDocGia);
        Task<List<DatCho>> GetDanhSachDatChoByTheThuAsync();
        Task<int> GetSoLuongDangChoAsync(int idSach);
        Task<bool> XuLyKhiCoSachTraAsync(int idSach); // Xử lý khi có sách trả về
        Task<bool> CapNhatTrangThaiDatChoAsync(int idDatCho, string trangThai);
        
        // === QUẢN LÝ GIA HẠN ===
        Task<bool> KiemTraCoTheGiaHanAsync(int idPhieuMuon);
        Task<GiaHan?> TaoYeuCauGiaHanAsync(int idPhieuMuon, string? lyDo = null);
        Task<bool> DuyetGiaHanAsync(int idGiaHan, int idNguoiDuyet, bool duyet = true);
        Task<List<GiaHan>> GetLichSuGiaHanByPhieuMuonAsync(int idPhieuMuon);
        Task<List<GiaHan>> GetDanhSachYeuCauGiaHanAsync(); // Cho thủ thư duyệt
        Task<int> GetSoLanDaGiaHanAsync(int idPhieuMuon);
        
        // === THỐNG KÊ ===
        Task<Dictionary<string, int>> GetThongKeDatChoAsync();
        Task<Dictionary<string, int>> GetThongKeGiaHanAsync();
        
        // === VALIDATION ===
        Task<string> KiemTraDieuKienDatChoAsync(int idDocGia, int idSach);
        Task<string> KiemTraDieuKienGiaHanAsync(int idPhieuMuon);
    }
} 