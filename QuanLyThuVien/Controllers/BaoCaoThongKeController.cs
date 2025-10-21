using Microsoft.AspNetCore.Mvc;
using QuanLyThuVien.Data;
using QuanLyThuVien.Models;

namespace QuanLyThuVien.Controllers
{
    public class BaoCaoThongKeController : Controller
    {
        private readonly ApplicationDbContext _db;

        public BaoCaoThongKeController(ApplicationDbContext db)
        {
            this._db = db;
        }

        public IActionResult Index()
        {
            try
            {
                var baoCao = new BaoCaoTongHop();
                
                // 1. Thống kê tổng quan
                baoCao.ThongKeTongQuan = GetThongKeTongQuan();
                
                // 2. Top 10 sách được mượn nhiều nhất
                baoCao.Top10SachMuonNhieu = GetTop10SachMuonNhieu();
                
                // 3. Top 10 độc giả mượn nhiều nhất
                baoCao.Top10DocGiaMuonNhieu = GetTop10DocGiaMuonNhieu();
                
                // 4. Thể loại được ưa thích
                baoCao.TheLoaiUaThich = GetTheLoaiUaThich();
                
                // 5. Thống kê 6 tháng gần nhất
                baoCao.ThongKe6ThangGanNhat = GetThongKe6ThangGanNhat();

                return View(baoCao);
            }
            catch (Exception ex)
            {
                TempData["error"] = "Lỗi khi tải báo cáo: " + ex.Message;
                return View(new BaoCaoTongHop());
            }
        }

        private ThongKeTongQuan GetThongKeTongQuan()
        {
            try
            {
                var now = DateTime.Now;
                
                return new ThongKeTongQuan
                {
                    TongSoSach = _db.Saches?.Count() ?? 0,
                    TongSoDocGia = _db.DocGias?.Count() ?? 0,
                    TongSoPhieuMuon = _db.PhieuMuons?.Count() ?? 0,
                    SoPhieuDangMuon = _db.CTPhieuMuon?.Count(c => c.TrangThai == TrangThaiCTPhieuMuon.DangMuon) ?? 0,
                    SoPhieuDaTra = _db.CTPhieuMuon?.Count(c => c.TrangThai == TrangThaiCTPhieuMuon.DaTra) ?? 0,
                    SoSachDangMuon = _db.CTPhieuMuon?.Where(c => c.TrangThai == TrangThaiCTPhieuMuon.DangMuon).Sum(c => c.SoLuongMuon) ?? 0,
                    SoSachConLai = _db.Saches?.Sum(s => s.SoLuong) ?? 0,
                    SoLuongPhieuQuaHan = (from pm in _db.PhieuMuons
                                          join ctpm in _db.CTPhieuMuon on pm.ID_PhieuMuon equals ctpm.ID_PhieuMuon
                                          where ctpm.TrangThai == TrangThaiCTPhieuMuon.DangMuon && pm.NgayHenTra < now
                                          select pm.ID_PhieuMuon).Distinct().Count()
                };
            }
            catch (Exception)
            {
                // Trả về object với giá trị mặc định nếu có lỗi
                return new ThongKeTongQuan
                {
                    TongSoSach = 0,
                    TongSoDocGia = 0,
                    TongSoPhieuMuon = 0,
                    SoPhieuDangMuon = 0,
                    SoPhieuDaTra = 0,
                    SoSachDangMuon = 0,
                    SoSachConLai = 0,
                    SoLuongPhieuQuaHan = 0
                };
            }
        }

        private List<SachMuonNhieu> GetTop10SachMuonNhieu()
        {
            try
            {
                var result = (from s in _db.Saches
                             join tg in _db.TacGias on s.ID_TacGia equals tg.ID_TacGia
                             join tl in _db.TheLoais on s.ID_TheLoai equals tl.ID_TheLoai
                             join ctpm in _db.CTPhieuMuon on s.ID_Sach equals ctpm.ID_Sach
                             join pm in _db.PhieuMuons on ctpm.ID_PhieuMuon equals pm.ID_PhieuMuon
                             group new { s, tg, tl, ctpm, pm } by new { s.ID_Sach, s.TenSach, tg.TenTacGia, tl.TenTheLoai } into g
                             select new SachMuonNhieu
                             {
                                 IdSach = g.Key.ID_Sach,
                                 TenSach = g.Key.TenSach ?? "",
                                 TenTacGia = g.Key.TenTacGia ?? "",
                                 TenTheLoai = g.Key.TenTheLoai ?? "",
                                 TongLuotMuon = g.Count(),
                                 TongSoLuongMuon = g.Sum(x => x.ctpm.SoLuongMuon),
                                 LanMuonCuoi = g.Max(x => x.pm.NgayTaoPhieu)
                             })
                             .OrderByDescending(x => x.TongSoLuongMuon)
                             .Take(10)
                             .ToList();

                return result ?? new List<SachMuonNhieu>();
            }
            catch (Exception)
            {
                return new List<SachMuonNhieu>();
            }
        }

        private List<DocGiaMuonNhieu> GetTop10DocGiaMuonNhieu()
        {
            try
            {
                var now = DateTime.Now;
                
                var result = (from dg in _db.DocGias
                             join ttv in _db.TheThuViens on dg.ID_The equals ttv.ID_The
                             join pm in _db.PhieuMuons on ttv.ID_The equals pm.ID_The
                             join ctpm in _db.CTPhieuMuon on pm.ID_PhieuMuon equals ctpm.ID_PhieuMuon
                             group new { dg, pm, ctpm } by new { dg.ID_DocGia, dg.TenDocGia, dg.Email } into g
                             select new DocGiaMuonNhieu
                             {
                                 IdDocGia = g.Key.ID_DocGia,
                                 TenDocGia = g.Key.TenDocGia ?? "",
                                 Email = g.Key.Email ?? "",
                                 SoPhieuMuon = g.Select(x => x.pm.ID_PhieuMuon).Distinct().Count(),
                                 TongSachMuon = g.Sum(x => x.ctpm.SoLuongMuon),
                                 LanMuonCuoi = g.Max(x => x.pm.NgayTaoPhieu),
                                 SoPhieuQuaHan = g.Count(x => x.ctpm.TrangThai == TrangThaiCTPhieuMuon.DangMuon && x.pm.NgayHenTra < now)
                             })
                             .OrderByDescending(x => x.TongSachMuon)
                             .Take(10)
                             .ToList();

                return result ?? new List<DocGiaMuonNhieu>();
            }
            catch (Exception)
            {
                return new List<DocGiaMuonNhieu>();
            }
        }

        private List<TheLoaiUaThich> GetTheLoaiUaThich()
        {
            try
            {
                var result = (from tl in _db.TheLoais
                             join s in _db.Saches on tl.ID_TheLoai equals s.ID_TheLoai
                             join ctpm in _db.CTPhieuMuon on s.ID_Sach equals ctpm.ID_Sach into sachMuon
                             from sm in sachMuon.DefaultIfEmpty()
                             group new { tl, s, sm } by new { tl.ID_TheLoai, tl.TenTheLoai } into g
                             let soLuotMuon = g.Count(x => x.sm != null)
                             let soSachTrongTheLoai = g.Select(x => x.s.ID_Sach).Distinct().Count()
                             select new TheLoaiUaThich
                             {
                                 IdTheLoai = g.Key.ID_TheLoai,
                                 TenTheLoai = g.Key.TenTheLoai ?? "",
                                 SoLuotMuon = soLuotMuon,
                                 SoSachTrongTheLoai = soSachTrongTheLoai,
                                 TyLeMuon = soSachTrongTheLoai > 0 ? (double)soLuotMuon / soSachTrongTheLoai * 100 : 0
                             })
                             .OrderByDescending(x => x.SoLuotMuon)
                             .ToList();

                return result ?? new List<TheLoaiUaThich>();
            }
            catch (Exception)
            {
                return new List<TheLoaiUaThich>();
            }
        }

        private List<ThongKeoTheoThang> GetThongKe6ThangGanNhat()
        {
            try
            {
                var now = DateTime.Now;
                var result = new List<ThongKeoTheoThang>();

                for (int i = 5; i >= 0; i--)
                {
                    var thang = now.AddMonths(-i);
                    var thongKe = new ThongKeoTheoThang
                    {
                        Thang = thang.Month,
                        Nam = thang.Year,
                        SoPhieuMuon = _db.PhieuMuons?.Count(pm => pm.NgayTaoPhieu.Month == thang.Month && pm.NgayTaoPhieu.Year == thang.Year) ?? 0,
                        SoPhieuTra = _db.CTPhieuMuon?.Count(ctpm => ctpm.NgayTra.HasValue && ctpm.NgayTra.Value.Month == thang.Month && ctpm.NgayTra.Value.Year == thang.Year) ?? 0,
                        SoDocGiaMoi = (from dg in _db.DocGias
                                      join ttv in _db.TheThuViens on dg.ID_The equals ttv.ID_The
                                      where ttv.NgayBD.Month == thang.Month && ttv.NgayBD.Year == thang.Year
                                      select dg).Count()
                    };
                    result.Add(thongKe);
                }

                return result;
            }
            catch (Exception)
            {
                return new List<ThongKeoTheoThang>();
            }
        }
    }
}
