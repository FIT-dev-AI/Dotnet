using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyThuVien.Models
{
    public class GiaHan
    {
        [Key]
        public int ID_GiaHan { get; set; }

        [Required]
        public int ID_PhieuMuon { get; set; }

        [Required]
        public DateTime NgayGiaHan { get; set; }

        [Required]
        public DateTime NgayTraCu { get; set; } // Ngày trả cũ

        [Required]
        public DateTime NgayTraMoi { get; set; } // Ngày trả mới sau gia hạn

        public int SoLanGiaHan { get; set; } // Số lần gia hạn của phiếu mượn này

        [Required]
        public int ID_NguoiDuyet { get; set; } // ID của thủ thư duyệt gia hạn

        public string? LyDo { get; set; }

        public string? GhiChu { get; set; }

        // Navigation properties
        [ForeignKey("ID_PhieuMuon")]
        public virtual PhieuMuon? PhieuMuon { get; set; }

        [ForeignKey("ID_NguoiDuyet")]
        public virtual TaiKhoan? NguoiDuyet { get; set; }
    }

    // Cấu hình cho hệ thống gia hạn  
    public static class CauHinhGiaHan
    {
        public const int SoLanGiaHanToiDa = 2; // Tối đa 2 lần gia hạn
        public const int SoNgayGiaHanMoiLan = 14; // Mỗi lần gia hạn 14 ngày
        public const int SoNgayTruocHanCoTheGiaHan = 3; // Có thể gia hạn trước hạn 3 ngày
    }
} 