using Microsoft.EntityFrameworkCore;
using QuanLyThuVien.Data;
using QuanLyThuVien.Models;

namespace QuanLyThuVien.Services
{
    public class DatChoGiaHanService : IDatChoGiaHanService
    {
        private readonly ApplicationDbContext _context;
        private readonly IThongBaoService _thongBaoService;
        private readonly ILogger<DatChoGiaHanService> _logger;

        public DatChoGiaHanService(ApplicationDbContext context, IThongBaoService thongBaoService, ILogger<DatChoGiaHanService> logger)
        {
            _context = context;
            _thongBaoService = thongBaoService;
            _logger = logger;
        }

        // === ĐẶT CHỖ ===
        
        public async Task<bool> DatChoSachAsync(int idDocGia, int idSach, string ghiChu = null)
        {
            try
            {
                // Kiểm tra điều kiện đặt chỗ
                var loi = await KiemTraDieuKienDatChoAsync(idDocGia, idSach);
                if (!string.IsNullOrEmpty(loi))
                {
                    _logger.LogWarning($"Đặt chỗ không hợp lệ - DocGia: {idDocGia}, Sach: {idSach}, Lỗi: {loi}");
                    return false;
                }

                // Tìm vị trí trong hàng đợi
                var soThuTu = await GetSoLuongDangChoAsync(idSach) + 1;

                var datCho = new DatCho
                {
                    ID_DocGia = idDocGia,
                    ID_Sach = idSach,
                    NgayDat = DateTime.Now,
                    NgayHetHan = DateTime.Now.AddDays(CauHinhDatCho.SoNgayHetHan),
                    TrangThai = TrangThaiDatCho.DangCho,
                    ThuTu = soThuTu,
                    GhiChu = ghiChu ?? ""
                };

                await _context.DatChos.AddAsync(datCho);
                await _context.SaveChangesAsync();

                // Tạo thông báo
                var thongBao = new ThongBao
                {
                    ID_DocGia = idDocGia,
                    TieuDe = "Đặt chỗ thành công",
                    NoiDung = $"Bạn đã đặt chỗ thành công cho sách ID: {idSach}. Vị trí trong hàng đợi: {soThuTu}",
                    LoaiThongBao = "ThongTin",
                    MucDo = "Thap",
                    NgayTao = DateTime.Now,
                    DaDoc = false
                };
                await _thongBaoService.CreateThongBaoAsync(thongBao);

                _logger.LogInformation($"Đặt chỗ thành công - DocGia: {idDocGia}, Sach: {idSach}, Số thứ tự: {soThuTu}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi đặt chỗ - DocGia: {idDocGia}, Sach: {idSach}");
                return false;
            }
        }

        public async Task<bool> HuyDatChoAsync(int idDatCho, int idDocGia)
        {
            try
            {
                var datCho = await _context.DatChos.FindAsync(idDatCho);
                if (datCho == null || datCho.ID_DocGia != idDocGia)
                    return false;

                if (datCho.TrangThai != TrangThaiDatCho.DangCho)
                    return false;

                datCho.TrangThai = TrangThaiDatCho.DaHuy;
                datCho.GhiChu += $" - Hủy bởi độc giả lúc {DateTime.Now}";

                // Cập nhật số thứ tự cho các đặt chỗ khác
                var danhSachConLai = await _context.DatChos
                    .Where(d => d.ID_Sach == datCho.ID_Sach && 
                               d.TrangThai == TrangThaiDatCho.DangCho && 
                               d.ThuTu > datCho.ThuTu)
                    .ToListAsync();

                foreach (var item in danhSachConLai)
                {
                    item.ThuTu--;
                }

                await _context.SaveChangesAsync();

                // Tạo thông báo
                var thongBao = new ThongBao
                {
                    ID_DocGia = idDocGia,
                    TieuDe = "Hủy đặt chỗ",
                    NoiDung = $"Bạn đã hủy đặt chỗ cho sách ID: {datCho.ID_Sach}",
                    LoaiThongBao = "ThongTin",
                    MucDo = "Thap",
                    NgayTao = DateTime.Now,
                    DaDoc = false
                };
                await _thongBaoService.CreateThongBaoAsync(thongBao);

                _logger.LogInformation($"Hủy đặt chỗ thành công - ID: {idDatCho}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi hủy đặt chỗ - ID: {idDatCho}");
                return false;
            }
        }

        public async Task<List<DatCho>> GetDanhSachDatChoByDocGiaAsync(int idDocGia)
        {
            return await _context.DatChos
                .Include(d => d.Sach)
                .Where(d => d.ID_DocGia == idDocGia)
                .OrderBy(d => d.NgayDat)
                .ToListAsync();
        }

        public async Task<List<DatCho>> GetDanhSachDatChoByTheThuAsync()
        {
            return await _context.DatChos
                .Include(d => d.Sach)
                .Include(d => d.DocGia)
                .Where(d => d.TrangThai == TrangThaiDatCho.DangCho)
                .OrderBy(d => d.ID_Sach)
                .ThenBy(d => d.ThuTu)
                .ToListAsync();
        }

        public async Task<int> GetSoLuongDangChoAsync(int idSach)
        {
            return await _context.DatChos.CountAsync(d => d.ID_Sach == idSach && d.TrangThai == TrangThaiDatCho.DangCho);
        }

        public async Task<bool> XuLyKhiCoSachTraAsync(int idSach)
        {
            try
            {
                // Tìm người đặt chỗ đầu tiên
                var datChoTiepTheo = await _context.DatChos
                    .Include(d => d.DocGia)
                    .Where(d => d.ID_Sach == idSach && d.TrangThai == TrangThaiDatCho.DangCho)
                    .OrderBy(d => d.ThuTu)
                    .FirstOrDefaultAsync();

                if (datChoTiepTheo == null)
                    return true; // Không có ai đặt chỗ

                // Cập nhật trạng thái
                datChoTiepTheo.TrangThai = TrangThaiDatCho.DaCoSach;
                datChoTiepTheo.GhiChu += $" - Sách đã có sẵn lúc {DateTime.Now}";

                // Tạo thông báo
                var thongBao = new ThongBao
                {
                    ID_DocGia = datChoTiepTheo.ID_DocGia,
                    TieuDe = "Sách đã có sẵn",
                    NoiDung = $"Sách bạn đặt chỗ đã có sẵn (ID: {idSach}). Vui lòng đến thư viện để mượn trong vòng {CauHinhDatCho.SoNgayHetHan} ngày.",
                    LoaiThongBao = "ThongTin",
                    MucDo = "Cao",
                    NgayTao = DateTime.Now,
                    DaDoc = false
                };
                await _thongBaoService.CreateThongBaoAsync(thongBao);

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Thông báo sách có sẵn - DatCho ID: {datChoTiepTheo.ID_DatCho}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi xử lý sách trả - Sach ID: {idSach}");
                return false;
            }
        }

        public async Task<bool> CapNhatTrangThaiDatChoAsync(int idDatCho, string trangThai)
        {
            try
            {
                var datCho = await _context.DatChos.FindAsync(idDatCho);
                if (datCho == null)
                    return false;

                datCho.TrangThai = trangThai;
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi cập nhật trạng thái đặt chỗ - ID: {idDatCho}");
                return false;
            }
        }

        // === GIA HẠN ===
        
        public async Task<bool> KiemTraCoTheGiaHanAsync(int idPhieuMuon)
        {
            var loi = await KiemTraDieuKienGiaHanAsync(idPhieuMuon);
            return string.IsNullOrEmpty(loi);
        }

        public async Task<GiaHan> TaoYeuCauGiaHanAsync(int idPhieuMuon, string lyDo = null)
        {
            try
            {
                var loi = await KiemTraDieuKienGiaHanAsync(idPhieuMuon);
                if (!string.IsNullOrEmpty(loi))
                {
                    _logger.LogWarning($"Tạo yêu cầu gia hạn không hợp lệ - PhieuMuon: {idPhieuMuon}, Lỗi: {loi}");
                    return null;
                }

                var phieuMuon = await _context.PhieuMuons.FindAsync(idPhieuMuon);
                if (phieuMuon == null) return null;

                var giaHan = new GiaHan
                {
                    ID_PhieuMuon = idPhieuMuon,
                    NgayGiaHan = DateTime.Now,
                    NgayTraCu = phieuMuon.NgayTra,
                    NgayTraMoi = phieuMuon.NgayTra.AddDays(CauHinhGiaHan.SoNgayGiaHanMoiLan),
                    SoLanGiaHan = await GetSoLanDaGiaHanAsync(idPhieuMuon) + 1,
                    LyDo = lyDo ?? "Yêu cầu gia hạn",
                    GhiChu = "Chờ duyệt"
                };

                await _context.GiaHans.AddAsync(giaHan);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Tạo yêu cầu gia hạn thành công - PhieuMuon: {idPhieuMuon}");
                return giaHan;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi tạo yêu cầu gia hạn - PhieuMuon: {idPhieuMuon}");
                return null;
            }
        }

        public async Task<bool> DuyetGiaHanAsync(int idGiaHan, int idNguoiDuyet, bool duyet = true)
        {
            try
            {
                var giaHan = await _context.GiaHans
                    .Include(g => g.PhieuMuon)
                    .FirstOrDefaultAsync(g => g.ID_GiaHan == idGiaHan);

                if (giaHan == null || giaHan.ID_NguoiDuyet != 0)
                    return false;

                giaHan.ID_NguoiDuyet = idNguoiDuyet;

                if (duyet)
                {
                    // Cập nhật ngày trả mới cho phiếu mượn
                    giaHan.PhieuMuon.NgayTra = giaHan.NgayTraMoi;
                    giaHan.GhiChu = "Đã duyệt";

                    // Tạo thông báo cho độc giả
                    var docGiaId = giaHan.PhieuMuon.ID_DocGia;
                    if (docGiaId > 0)
                    {
                        var thongBao = new ThongBao
                        {
                            ID_DocGia = docGiaId,
                            TieuDe = "Gia hạn được chấp thuận",
                            NoiDung = $"Yêu cầu gia hạn của bạn đã được chấp thuận. Ngày trả mới: {giaHan.NgayTraMoi:dd/MM/yyyy}",
                            LoaiThongBao = "ThongTin",
                            MucDo = "Thap",
                            NgayTao = DateTime.Now,
                            DaDoc = false,
                            ID_PhieuMuon = giaHan.ID_PhieuMuon
                        };
                        await _thongBaoService.CreateThongBaoAsync(thongBao);
                    }
                }
                else
                {
                    giaHan.GhiChu = "Bị từ chối";
                    
                    // Tạo thông báo từ chối
                    var docGiaId = giaHan.PhieuMuon.ID_DocGia;
                    if (docGiaId > 0)
                    {
                        var thongBao = new ThongBao
                        {
                            ID_DocGia = docGiaId,
                            TieuDe = "Gia hạn bị từ chối",
                            NoiDung = "Yêu cầu gia hạn của bạn đã bị từ chối. Vui lòng trả sách đúng hạn.",
                            LoaiThongBao = "CanhBao",
                            MucDo = "Cao",
                            NgayTao = DateTime.Now,
                            DaDoc = false,
                            ID_PhieuMuon = giaHan.ID_PhieuMuon
                        };
                        await _thongBaoService.CreateThongBaoAsync(thongBao);
                    }
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Duyệt gia hạn thành công - ID: {idGiaHan}, Kết quả: {(duyet ? "Chấp thuận" : "Từ chối")}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi duyệt gia hạn - ID: {idGiaHan}");
                return false;
            }
        }

        public async Task<List<GiaHan>> GetLichSuGiaHanByPhieuMuonAsync(int idPhieuMuon)
        {
            return await _context.GiaHans
                .Where(g => g.ID_PhieuMuon == idPhieuMuon)
                .OrderByDescending(g => g.NgayGiaHan)
                .ToListAsync();
        }

        public async Task<List<GiaHan>> GetDanhSachYeuCauGiaHanAsync()
        {
            return await _context.GiaHans
                .Include(g => g.PhieuMuon)
                    .ThenInclude(p => p.CTPhieuMuon)
                        .ThenInclude(ct => ct.Sach)
                .Where(g => g.ID_NguoiDuyet == 0) // Chưa được duyệt
                .OrderBy(g => g.NgayGiaHan)
                .ToListAsync();
        }

        public async Task<int> GetSoLanDaGiaHanAsync(int idPhieuMuon)
        {
            return await _context.GiaHans
                .Where(g => g.ID_PhieuMuon == idPhieuMuon && g.ID_NguoiDuyet > 0 && g.GhiChu == "Đã duyệt")
                .CountAsync();
        }

        // === THỐNG KÊ ===
        
        public async Task<Dictionary<string, int>> GetThongKeDatChoAsync()
        {
            var thongKe = new Dictionary<string, int>();

            thongKe["DangCho"] = await _context.DatChos.CountAsync(d => d.TrangThai == TrangThaiDatCho.DangCho);
            thongKe["DaCoSach"] = await _context.DatChos.CountAsync(d => d.TrangThai == TrangThaiDatCho.DaCoSach);
            thongKe["DaHuy"] = await _context.DatChos.CountAsync(d => d.TrangThai == TrangThaiDatCho.DaHuy);
            thongKe["HetHan"] = await _context.DatChos.CountAsync(d => d.TrangThai == TrangThaiDatCho.HetHan);

            return thongKe;
        }

        public async Task<Dictionary<string, int>> GetThongKeGiaHanAsync()
        {
            var thongKe = new Dictionary<string, int>();

            thongKe["ChoXuLy"] = await _context.GiaHans.CountAsync(g => g.ID_NguoiDuyet == 0);
            thongKe["DaChapThuan"] = await _context.GiaHans.CountAsync(g => g.ID_NguoiDuyet > 0 && g.GhiChu == "Đã duyệt");
            thongKe["BiTuChoi"] = await _context.GiaHans.CountAsync(g => g.ID_NguoiDuyet > 0 && g.GhiChu == "Bị từ chối");

            return thongKe;
        }

        // === VALIDATION ===
        
        public async Task<string> KiemTraDieuKienDatChoAsync(int idDocGia, int idSach)
        {
            // Kiểm tra sách có tồn tại
            var sach = await _context.Saches.FindAsync(idSach);
            if (sach == null)
                return "Sách không tồn tại";

            // Kiểm tra độc giả có tồn tại
            var docGia = await _context.DocGias.FindAsync(idDocGia);
            if (docGia == null)
                return "Độc giả không tồn tại";

            // Kiểm tra sách có đang được mượn không
            var sachDangMuon = await _context.CTPhieuMuon
                .AnyAsync(ct => ct.ID_Sach == idSach && ct.TrangThai == TrangThaiCTPhieuMuon.DangMuon);
            
            if (!sachDangMuon)
                return "Sách hiện đang có sẵn, có thể mượn trực tiếp";

            // Kiểm tra độc giả đã đặt chỗ sách này chưa
            var daDatCho = await _context.DatChos
                .AnyAsync(d => d.ID_DocGia == idDocGia && d.ID_Sach == idSach && 
                              d.TrangThai == TrangThaiDatCho.DangCho);
            
            if (daDatCho)
                return "Bạn đã đặt chỗ sách này rồi";

            // Kiểm tra độc giả có đang mượn sách này không
            // Tìm ID_The của DocGia trước
            var docGiaThe = await _context.DocGias
                .Where(d => d.ID_DocGia == idDocGia)
                .Select(d => d.ID_The)
                .FirstOrDefaultAsync();
                
            var dangMuonSach = await _context.PhieuMuons
                .Include(p => p.CTPhieuMuon)
                .Where(p => p.ID_The == docGiaThe)
                .AnyAsync(p => p.CTPhieuMuon.Any(ct => ct.ID_Sach == idSach && ct.TrangThai == TrangThaiCTPhieuMuon.DangMuon));
            
            if (dangMuonSach)
                return "Bạn đang mượn sách này";

            return string.Empty; // Không có lỗi
        }

        public async Task<string> KiemTraDieuKienGiaHanAsync(int idPhieuMuon)
        {
            var phieuMuon = await _context.PhieuMuons
                .Include(p => p.CTPhieuMuon)
                .FirstOrDefaultAsync(p => p.ID_PhieuMuon == idPhieuMuon);

            if (phieuMuon == null)
                return "Phiếu mượn không tồn tại";

            // Kiểm tra phiếu mượn có đang hoạt động không
            if (phieuMuon.TrangThai == TrangThaiPhieuMuon.DaTra)
                return "Phiếu mượn đã được trả";

            // Kiểm tra đã quá hạn chưa
            if (DateTime.Now > phieuMuon.NgayTra)
                return "Phiếu mượn đã quá hạn, không thể gia hạn";

            // Kiểm tra có thể gia hạn trước hạn bao nhiêu ngày
            var soNgayConLai = (phieuMuon.NgayTra - DateTime.Now).Days;
            if (soNgayConLai > CauHinhGiaHan.SoNgayTruocHanCoTheGiaHan)
                return $"Chỉ có thể gia hạn trước hạn {CauHinhGiaHan.SoNgayTruocHanCoTheGiaHan} ngày";

            // Kiểm tra số lần gia hạn
            var soLanDaGiaHan = await GetSoLanDaGiaHanAsync(idPhieuMuon);
            if (soLanDaGiaHan >= CauHinhGiaHan.SoLanGiaHanToiDa)
                return $"Đã đạt số lần gia hạn tối đa ({CauHinhGiaHan.SoLanGiaHanToiDa} lần)";

            // Kiểm tra có yêu cầu gia hạn đang chờ xử lý không
            var coYeuCauDangCho = await _context.GiaHans
                .AnyAsync(g => g.ID_PhieuMuon == idPhieuMuon && g.ID_NguoiDuyet == 0);
            
            if (coYeuCauDangCho)
                return "Đã có yêu cầu gia hạn đang chờ xử lý";

            // Kiểm tra sách có người đặt chỗ không
            var sachIds = phieuMuon.CTPhieuMuon.Select(ct => ct.ID_Sach).ToList();
            var coNguoiDatCho = await _context.DatChos
                .AnyAsync(d => sachIds.Contains(d.ID_Sach) && d.TrangThai == TrangThaiDatCho.DangCho);
            
            if (coNguoiDatCho)
                return "Có người đang đặt chỗ sách này, không thể gia hạn";

            return string.Empty; // Không có lỗi
        }
    }
} 