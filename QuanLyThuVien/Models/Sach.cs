using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyThuVien.Models
{
    public class Sach
    {
        private int _ID_Sach;
        private string _TenSach;
        private double _GiaTien;
        private int _SoLuong;
        private string _UrlImg;
        private DateTime _NgayNhap;
        private int _ID_TheLoai;
        private TheLoai _TheLoai;

        private int _ID_TacGia;
        private TacGia _TacGia;

        private ICollection<CTPhieuMuon> _CTPhieuMuon;

        [Key]
        public int ID_Sach { get => _ID_Sach; set => _ID_Sach = value; }
        [Required]
        public string TenSach { get => _TenSach; set => _TenSach = value; }

        public double GiaTien { get => _GiaTien; set => _GiaTien = value; }
        public int SoLuong { get => _SoLuong; set => _SoLuong = value; }
        public string UrlImg { get => _UrlImg; set => _UrlImg = value; }
        public DateTime NgayNhap { get => _NgayNhap; set => _NgayNhap = value; }
        public int ID_TheLoai { get => _ID_TheLoai; set => _ID_TheLoai = value; }
        [ForeignKey("ID_TheLoai")]
        public TheLoai TheLoai { get => _TheLoai; set => _TheLoai = value; }

        public int ID_TacGia { get => _ID_TacGia; set => _ID_TacGia = value; }
        [ForeignKey("ID_TacGia")]
        public TacGia TacGia { get => _TacGia; set => _TacGia = value; }

        public ICollection<CTPhieuMuon> CTPhieuMuon { get => _CTPhieuMuon; set => _CTPhieuMuon = value; }

        // QR Code path
        public string? QrCodePath { get; set; }

        // Helper properties cho cảnh báo số lượng thấp
        [NotMapped]
        public bool IsLowStock => SoLuong <= CauHinhKhoSach.NgươngSoLuongThap;
        
        [NotMapped]
        public bool IsOutOfStock => SoLuong <= 0;
        
        [NotMapped]
        public string TrangThaiTonKho
        {
            get
            {
                if (IsOutOfStock) return "Hết hàng";
                if (IsLowStock) return "Sắp hết";
                return "Còn hàng";
            }
        }
        
        [NotMapped]
        public string CssClassTonKho
        {
            get
            {
                if (IsOutOfStock) return "text-danger";
                if (IsLowStock) return "text-warning";
                return "text-success";
            }
        }

        // Helper property for QR code
        [NotMapped]
        public bool HasQrCode => !string.IsNullOrEmpty(QrCodePath);

        public Sach() { }

        public Sach(int iD_Sach, string tenSach, double giaTien, int soLuong, string urlImg, DateTime ngayNhap)
        {
            ID_Sach = iD_Sach;
            TenSach = tenSach;
            GiaTien = giaTien;
            SoLuong = soLuong;
            UrlImg = urlImg;
            NgayNhap = ngayNhap;
        }

        public Sach(string tenSach, DateTime ngayNhap, double giaTien, int soLuong, string urlImg, int idTacGia, int idTheLoai)
        {
            TenSach = tenSach;
            GiaTien = giaTien;
            SoLuong = soLuong;
            UrlImg = urlImg;
            NgayNhap = ngayNhap;
            ID_TacGia = idTacGia;
            ID_TheLoai = idTheLoai;
        }
    }
    
    // Constants cho cấu hình kho sách
    public static class CauHinhKhoSach
    {
        public const int NgươngSoLuongThap = 5;      // Cảnh báo khi ≤ 5 cuốn
        public const int NgươngSoLuongKhanCap = 2;   // Cảnh báo khẩn cấp khi ≤ 2 cuốn
        public const int SoLuongToiThieu = 0;        // Hết hàng khi = 0
    }
}
