namespace QuanLyThuVien.Models
{
    // Model cho thống kê tổng quan
    public class ThongKeTongQuan
    {
        public int TongSoSach { get; set; }
        public int TongSoDocGia { get; set; }
        public int TongSoPhieuMuon { get; set; }
        public int SoPhieuDangMuon { get; set; }
        public int SoPhieuDaTra { get; set; }
        public int SoSachDangMuon { get; set; }
        public int SoSachConLai { get; set; }
        public int SoLuongPhieuQuaHan { get; set; }
    }

    // Model cho sách được mượn nhiều nhất
    public class SachMuonNhieu
    {
        public int IdSach { get; set; }
        public string TenSach { get; set; }
        public string TenTacGia { get; set; }
        public string TenTheLoai { get; set; }
        public int TongLuotMuon { get; set; }
        public int TongSoLuongMuon { get; set; }
        public DateTime LanMuonCuoi { get; set; }
    }

    // Model cho độc giả mượn nhiều nhất
    public class DocGiaMuonNhieu
    {
        public int IdDocGia { get; set; }
        public string TenDocGia { get; set; }
        public string Email { get; set; }
        public int SoPhieuMuon { get; set; }
        public int TongSachMuon { get; set; }
        public DateTime LanMuonCuoi { get; set; }
        public int SoPhieuQuaHan { get; set; }
    }

    // Model cho thể loại được ưa thích
    public class TheLoaiUaThich
    {
        public int IdTheLoai { get; set; }
        public string TenTheLoai { get; set; }
        public int SoLuotMuon { get; set; }
        public int SoSachTrongTheLoai { get; set; }
        public double TyLeMuon { get; set; }
    }

    // Model cho thống kê theo thời gian
    public class ThongKeoTheoThang
    {
        public int Thang { get; set; }
        public int Nam { get; set; }
        public int SoPhieuMuon { get; set; }
        public int SoPhieuTra { get; set; }
        public int SoDocGiaMoi { get; set; }
    }

    // Model chính cho báo cáo tổng hợp
    public class BaoCaoTongHop
    {
        public ThongKeTongQuan ThongKeTongQuan { get; set; }
        public List<SachMuonNhieu> Top10SachMuonNhieu { get; set; }
        public List<DocGiaMuonNhieu> Top10DocGiaMuonNhieu { get; set; }
        public List<TheLoaiUaThich> TheLoaiUaThich { get; set; }
        public List<ThongKeoTheoThang> ThongKe6ThangGanNhat { get; set; }

        public BaoCaoTongHop()
        {
            Top10SachMuonNhieu = new List<SachMuonNhieu>();
            Top10DocGiaMuonNhieu = new List<DocGiaMuonNhieu>();
            TheLoaiUaThich = new List<TheLoaiUaThich>();
            ThongKe6ThangGanNhat = new List<ThongKeoTheoThang>();
        }
    }
} 