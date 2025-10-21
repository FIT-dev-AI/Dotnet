using Microsoft.EntityFrameworkCore;
using QuanLyThuVien.Data;
using QuanLyThuVien.Models;
using System.Net.Mail;
using System.Net;

namespace QuanLyThuVien.Services
{
    public class ThongBaoService : IThongBaoService
    {
        private readonly ApplicationDbContext _db;
        private readonly ILogger<ThongBaoService> _logger;

        public ThongBaoService(ApplicationDbContext db, ILogger<ThongBaoService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<List<ThongBao>> GetThongBaoByDocGiaAsync(int docGiaId)
        {
            try
            {
                return await _db.ThongBaos
                    .Where(tb => tb.ID_DocGia == docGiaId)
                    .Include(tb => tb.PhieuMuon)
                    .Include(tb => tb.Sach)
                    .OrderByDescending(tb => tb.NgayTao)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy thông báo cho độc giả {DocGiaId}", docGiaId);
                return new List<ThongBao>();
            }
        }

        public async Task<ThongBao> CreateThongBaoAsync(ThongBao thongBao)
        {
            try
            {
                _db.ThongBaos.Add(thongBao);
                await _db.SaveChangesAsync();
                return thongBao;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo thông báo mới");
                return null;
            }
        }

        public async Task<bool> MarkAsReadAsync(int thongBaoId)
        {
            try
            {
                var thongBao = await _db.ThongBaos.FindAsync(thongBaoId);
                if (thongBao != null)
                {
                    thongBao.DaDoc = true;
                    await _db.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đánh dấu đã đọc thông báo {ThongBaoId}", thongBaoId);
                return false;
            }
        }

        public async Task<bool> DeleteThongBaoAsync(int thongBaoId)
        {
            try
            {
                var thongBao = await _db.ThongBaos.FindAsync(thongBaoId);
                if (thongBao != null)
                {
                    _db.ThongBaos.Remove(thongBao);
                    await _db.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi xóa thông báo {ThongBaoId}", thongBaoId);
                return false;
            }
        }

        public async Task<int> GetSoThongBaoChuaDocAsync(int docGiaId)
        {
            try
            {
                return await _db.ThongBaos
                    .CountAsync(tb => tb.ID_DocGia == docGiaId && !tb.DaDoc);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đếm thông báo chưa đọc cho độc giả {DocGiaId}", docGiaId);
                return 0;
            }
        }

        public async Task<List<NhacNhoTra>> GetNhacNhoCanGuiAsync()
        {
            try
            {
                return await _db.NhacNhoTras
                    .Where(nh => !nh.DaGui && nh.NgayNhacNho <= DateTime.Now)
                    .Include(nh => nh.PhieuMuon)
                    .Include(nh => nh.DocGia)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy danh sách nhắc nhở cần gửi");
                return new List<NhacNhoTra>();
            }
        }

        public async Task<bool> CreateNhacNhoAsync(int phieuMuonId, string loaiNhacNho)
        {
            try
            {
                var phieuMuon = await _db.PhieuMuons
                    .Include(pm => pm.TheThuVien)
                    .FirstOrDefaultAsync(pm => pm.ID_PhieuMuon == phieuMuonId);

                if (phieuMuon == null) return false;

                // Lấy thông tin độc giả từ thẻ thư viện
                var docGia = await _db.DocGias
                    .FirstOrDefaultAsync(dg => dg.ID_The == phieuMuon.ID_The);

                if (docGia == null) return false;

                var nhacNho = new NhacNhoTra
                {
                    ID_PhieuMuon = phieuMuonId,
                    ID_DocGia = docGia.ID_DocGia,
                    LoaiNhacNho = loaiNhacNho,
                    NgayNhacNho = DateTime.Now,
                    NoiDung = TaoNoiDungNhacNho(loaiNhacNho, phieuMuon),
                    PhuongThucGui = "ThongBao",
                    TrangThai = "ChuaGui"
                };

                _db.NhacNhoTras.Add(nhacNho);
                await _db.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo nhắc nhở cho phiếu mượn {PhieuMuonId}", phieuMuonId);
                return false;
            }
        }

        public async Task<bool> MarkNhacNhoAsSentAsync(int nhacNhoId)
        {
            try
            {
                var nhacNho = await _db.NhacNhoTras.FindAsync(nhacNhoId);
                if (nhacNho != null)
                {
                    nhacNho.DaGui = true;
                    nhacNho.NgayGui = DateTime.Now;
                    nhacNho.TrangThai = "DaGui";
                    await _db.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi đánh dấu nhắc nhở đã gửi {NhacNhoId}", nhacNhoId);
                return false;
            }
        }

        public async Task TaoThongBaoSapHetHanAsync()
        {
            try
            {
                var soNgayNhac = int.Parse(await GetCauHinhAsync(ThongBaoConfig.SO_NGAY_NHAC_TRUOC_HET_HAN) ?? "3");
                var ngayKiemTra = DateTime.Now.AddDays(soNgayNhac).Date;

                var phieuSapHetHan = await _db.PhieuMuons
                    .Include(pm => pm.CTPhieuMuon)
                    .ThenInclude(ct => ct.Sach)
                    .Where(pm => pm.NgayHenTra.Date == ngayKiemTra && 
                                pm.CTPhieuMuon.Any(ct => ct.TrangThai == TrangThaiCTPhieuMuon.DangMuon))
                    .ToListAsync();

                foreach (var phieu in phieuSapHetHan)
                {
                    // Lấy thông tin độc giả từ thẻ thư viện
                    var docGia = await _db.DocGias
                        .FirstOrDefaultAsync(dg => dg.ID_The == phieu.ID_The);

                    if (docGia == null) continue;

                    var sachDangMuon = phieu.CTPhieuMuon.Where(ct => ct.TrangThai == TrangThaiCTPhieuMuon.DangMuon).ToList();
                    var danhSachTenSach = string.Join(", ", sachDangMuon.Select(s => s.Sach.TenSach));

                    var thongBao = new ThongBao
                    {
                        TieuDe = "Nhắc nhở trả sách",
                        NoiDung = $"Bạn có {sachDangMuon.Count} cuốn sách sắp đến hạn trả ({danhSachTenSach}). Ngày hẹn trả: {phieu.NgayHenTra:dd/MM/yyyy}. Vui lòng chuẩn bị trả sách đúng hạn để tránh phí phạt.",
                        LoaiThongBao = "SapHetHan",
                        MucDo = "Quan Trong",
                        ID_DocGia = docGia.ID_DocGia,
                        ID_PhieuMuon = phieu.ID_PhieuMuon
                    };

                    await CreateThongBaoAsync(thongBao);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo thông báo sắp hết hạn");
            }
        }

        public async Task TaoThongBaoQuaHanAsync()
        {
            try
            {
                var phieuQuaHan = await _db.PhieuMuons
                    .Include(pm => pm.CTPhieuMuon)
                    .ThenInclude(ct => ct.Sach)
                    .Where(pm => pm.NgayHenTra < DateTime.Now.Date && 
                                pm.CTPhieuMuon.Any(ct => ct.TrangThai == TrangThaiCTPhieuMuon.DangMuon))
                    .ToListAsync();

                foreach (var phieu in phieuQuaHan)
                {
                    // Lấy thông tin độc giả từ thẻ thư viện
                    var docGia = await _db.DocGias
                        .FirstOrDefaultAsync(dg => dg.ID_The == phieu.ID_The);

                    if (docGia == null) continue;

                    var sachDangMuon = phieu.CTPhieuMuon.Where(ct => ct.TrangThai == TrangThaiCTPhieuMuon.DangMuon).ToList();
                    if (sachDangMuon.Any())
                    {
                        var soNgayQuaHan = (DateTime.Now - phieu.NgayHenTra).Days;
                        var tenSach = string.Join(", ", sachDangMuon.Select(ct => ct.Sach?.TenSach ?? ""));

                        var thongBao = new ThongBao
                        {
                            ID_DocGia = docGia.ID_DocGia,
                            TieuDe = "Thông báo quá hạn trả sách",
                            NoiDung = $"Sách '{tenSach}' đã quá hạn trả {soNgayQuaHan} ngày. Vui lòng đến thư viện để trả sách.",
                            LoaiThongBao = "CanhBao",
                            MucDo = soNgayQuaHan > 7 ? "Cao" : "Trung Binh",
                            NgayTao = DateTime.Now,
                            DaDoc = false,
                            ID_PhieuMuon = phieu.ID_PhieuMuon
                        };

                        await CreateThongBaoAsync(thongBao);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo thông báo quá hạn");
            }
        }

        public async Task TaoThongBaoChaoMungAsync(int docGiaId)
        {
            try
            {
                var thongBao = new ThongBao
                {
                    TieuDe = "Chào mừng đến với thư viện!",
                    NoiDung = "Chào mừng bạn đã đăng ký thành công tài khoản thư viện. Hãy khám phá kho tàng sách phong phú của chúng tôi!",
                    LoaiThongBao = "ThongTin",
                    MucDo = "Thong",
                    ID_DocGia = docGiaId
                };

                await CreateThongBaoAsync(thongBao);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo thông báo chào mừng cho độc giả {DocGiaId}", docGiaId);
            }
        }

        public async Task TaoThongBaoSachMoiAsync(int sachId)
        {
            try
            {
                var sach = await _db.Saches
                    .Include(s => s.TacGia)
                    .Include(s => s.TheLoai)
                    .FirstOrDefaultAsync(s => s.ID_Sach == sachId);

                if (sach == null) return;

                // Gửi thông báo cho tất cả độc giả về sách mới
                var allDocGia = await _db.DocGias.ToListAsync();

                foreach (var docGia in allDocGia)
                {
                    var thongBao = new ThongBao
                    {
                        ID_DocGia = docGia.ID_DocGia,
                        TieuDe = "📚 Sách mới vừa được thêm vào thư viện!",
                        NoiDung = $"Sách '{sach.TenSach}' của tác giả {sach.TacGia?.TenTacGia} (thể loại {sach.TheLoai?.TenTheLoai}) vừa được thêm vào thư viện. Hãy đến mượn ngay!",
                        LoaiThongBao = "SachMoi",
                        MucDo = "Thong",
                        ID_Sach = sachId
                    };

                    await CreateThongBaoAsync(thongBao);
                }

                await _db.SaveChangesAsync();
                _logger.LogInformation($"Đã tạo thông báo sách mới cho {allDocGia.Count} độc giả");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Lỗi khi tạo thông báo sách mới cho sách {sachId}");
            }
        }

        public async Task<bool> GuiEmailAsync(string email, string tieuDe, string noiDung)
        {
            try
            {
                // Tạm thời chỉ log, không gửi email thật
                _logger.LogInformation("Gửi email đến {Email}: {TieuDe}", email, tieuDe);
                return await Task.FromResult(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gửi email đến {Email}", email);
                return false;
            }
        }

        public async Task<bool> GuiSMSAsync(string sdt, string noiDung)
        {
            try
            {
                _logger.LogInformation("Gửi SMS đến {SDT}: {NoiDung}", sdt, noiDung);
                return await Task.FromResult(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi gửi SMS đến {SDT}", sdt);
                return false;
            }
        }

        public async Task<string> GetCauHinhAsync(string tenCauHinh)
        {
            try
            {
                var cauHinh = await _db.CauHinhThongBaos
                    .FirstOrDefaultAsync(ch => ch.TenCauHinh == tenCauHinh);
                return cauHinh?.GiaTri;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy cấu hình {TenCauHinh}", tenCauHinh);
                return null;
            }
        }

        public async Task<bool> SetCauHinhAsync(string tenCauHinh, string giaTri)
        {
            try
            {
                var cauHinh = await _db.CauHinhThongBaos
                    .FirstOrDefaultAsync(ch => ch.TenCauHinh == tenCauHinh);

                if (cauHinh == null)
                {
                    cauHinh = new CauHinhThongBao
                    {
                        TenCauHinh = tenCauHinh,
                        GiaTri = giaTri,
                        NgayCapNhat = DateTime.Now
                    };
                    _db.CauHinhThongBaos.Add(cauHinh);
                }
                else
                {
                    cauHinh.GiaTri = giaTri;
                    cauHinh.NgayCapNhat = DateTime.Now;
                }

                await _db.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi thiết lập cấu hình {TenCauHinh}", tenCauHinh);
                return false;
            }
        }

        public async Task TaoThongBaoAsync(int docGiaId, string tieuDe, string noiDung, string loaiThongBao)
        {
            try
            {
                var thongBao = new ThongBao
                {
                    ID_DocGia = docGiaId,
                    TieuDe = tieuDe,
                    NoiDung = noiDung,
                    LoaiThongBao = loaiThongBao,
                    MucDo = "Thong",
                    NgayTao = DateTime.Now,
                    DaDoc = false
                };

                await CreateThongBaoAsync(thongBao);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo thông báo cho độc giả {DocGiaId}", docGiaId);
            }
        }

        private string TaoNoiDungNhacNho(string loaiNhacNho, PhieuMuon phieuMuon)
        {
            return loaiNhacNho switch
            {
                "SapHetHan" => $"Bạn có sách sắp đến hạn trả vào ngày {phieuMuon.NgayHenTra:dd/MM/yyyy}. Vui lòng chuẩn bị trả sách đúng hạn.",
                "QuaHan1Ngay" => $"Bạn có sách đã quá hạn 1 ngày (hạn trả: {phieuMuon.NgayHenTra:dd/MM/yyyy}). Vui lòng trả sách ngay.",
                "QuaHan3Ngay" => $"Bạn có sách đã quá hạn 3 ngày (hạn trả: {phieuMuon.NgayHenTra:dd/MM/yyyy}). Bạn sẽ bị phạt nếu không trả sớm.",
                "QuaHan7Ngay" => $"Bạn có sách đã quá hạn 7 ngày (hạn trả: {phieuMuon.NgayHenTra:dd/MM/yyyy}). Vui lòng liên hệ thư viện ngay.",
                _ => "Bạn có thông báo từ thư viện."
            };
        }

        // Tạo thông báo cảnh báo số lượng sách thấp cho Admin
        public async Task TaoThongBaoCanhBaoSoLuongThapAsync()
        {
            try
            {
                // Lấy danh sách sách sắp hết (≤ 5 cuốn) và hết hàng (= 0 cuốn)
                var sachSapHet = await _db.Saches
                    .Include(s => s.TacGia)
                    .Include(s => s.TheLoai)
                    .Where(s => s.SoLuong > 0 && s.SoLuong <= CauHinhKhoSach.NgươngSoLuongThap)
                    .ToListAsync();

                var sachHetHang = await _db.Saches
                    .Include(s => s.TacGia)
                    .Include(s => s.TheLoai)
                    .Where(s => s.SoLuong <= 0)
                    .ToListAsync();

                // Lấy tài khoản Admin để gửi thông báo
                var adminAccounts = await _db.TaiKhoans
                    .Where(tk => tk.VaiTro == "Admin")
                    .ToListAsync();

                var docGiaAdmins = await _db.DocGias
                    .Where(dg => adminAccounts.Select(a => a.ID_TaiKhoan).Contains(dg.ID_TaiKhoan))
                    .ToListAsync();

                // Tạo thông báo cho sách hết hàng
                if (sachHetHang.Any())
                {
                    var noiDungHetHang = $"🚨 CẢM BÁO KHẨN CẤP: {sachHetHang.Count} sách đã hết hàng!\n\n" +
                                       string.Join("\n", sachHetHang.Take(5).Select(s => $"• {s.TenSach} - {s.TacGia?.TenTacGia}")) +
                                       (sachHetHang.Count > 5 ? $"\n... và {sachHetHang.Count - 5} sách khác" : "");

                    foreach (var admin in docGiaAdmins)
                    {
                        var thongBao = new ThongBao
                        {
                            ID_DocGia = admin.ID_DocGia,
                            TieuDe = "🚨 Cảnh báo: Sách hết hàng",
                            NoiDung = noiDungHetHang,
                            LoaiThongBao = "CanhBaoKho",
                            MucDo = "Khan Cap"
                        };

                        await CreateThongBaoAsync(thongBao);
                    }

                    _logger.LogWarning($"Đã tạo cảnh báo hết hàng cho {sachHetHang.Count} sách");
                }

                // Tạo thông báo cho sách sắp hết
                if (sachSapHet.Any())
                {
                    var noiDungSapHet = $"⚠️ CẢNH BÁO: {sachSapHet.Count} sách sắp hết (≤ 5 cuốn)!\n\n" +
                                      string.Join("\n", sachSapHet.Take(5).Select(s => $"• {s.TenSach} - còn {s.SoLuong} cuốn")) +
                                      (sachSapHet.Count > 5 ? $"\n... và {sachSapHet.Count - 5} sách khác" : "") +
                                      "\n\nVui lòng chuẩn bị nhập thêm sách.";

                    foreach (var admin in docGiaAdmins)
                    {
                        var thongBao = new ThongBao
                        {
                            ID_DocGia = admin.ID_DocGia,
                            TieuDe = "⚠️ Cảnh báo: Sách sắp hết",
                            NoiDung = noiDungSapHet,
                            LoaiThongBao = "CanhBaoKho",
                            MucDo = "Quan Trong"
                        };

                        await CreateThongBaoAsync(thongBao);
                    }

                    _logger.LogInformation($"Đã tạo cảnh báo sắp hết cho {sachSapHet.Count} sách");
                }

                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tạo thông báo cảnh báo số lượng sách thấp");
            }
        }
    }
} 