using QuanLyThuVien.Models;

namespace QuanLyThuVien.Services
{
    public interface IThongBaoService
    {
        // Quản lý thông báo
        Task<List<ThongBao>> GetThongBaoByDocGiaAsync(int docGiaId);
        Task<ThongBao> CreateThongBaoAsync(ThongBao thongBao);
        Task<bool> MarkAsReadAsync(int thongBaoId);
        Task<bool> DeleteThongBaoAsync(int thongBaoId);
        Task<int> GetSoThongBaoChuaDocAsync(int docGiaId);

        // Quản lý nhắc nhở
        Task<List<NhacNhoTra>> GetNhacNhoCanGuiAsync();
        Task<bool> CreateNhacNhoAsync(int phieuMuonId, string loaiNhacNho);
        Task<bool> MarkNhacNhoAsSentAsync(int nhacNhoId);

        // Tự động tạo thông báo
        Task TaoThongBaoSapHetHanAsync();
        Task TaoThongBaoQuaHanAsync();
        Task TaoThongBaoChaoMungAsync(int docGiaId);
        Task TaoThongBaoSachMoiAsync(int sachId);
        Task TaoThongBaoCanhBaoSoLuongThapAsync();
        Task TaoThongBaoAsync(int docGiaId, string tieuDe, string noiDung, string loaiThongBao);

        // Gửi thông báo
        Task<bool> GuiEmailAsync(string email, string tieuDe, string noiDung);
        Task<bool> GuiSMSAsync(string sdt, string noiDung);
        
        // Cấu hình
        Task<string> GetCauHinhAsync(string tenCauHinh);
        Task<bool> SetCauHinhAsync(string tenCauHinh, string giaTri);
    }
} 