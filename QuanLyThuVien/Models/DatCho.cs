using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyThuVien.Models
{
    public class DatCho
    {
        [Key]
        public int ID_DatCho { get; set; }

        [Required]
        public int ID_DocGia { get; set; }

        [Required]
        public int ID_Sach { get; set; }

        [Required]
        public DateTime NgayDat { get; set; }

        public DateTime? NgayHetHan { get; set; } // Hết hạn đặt chỗ sau 3 ngày

        [Required]
        [StringLength(50)]
        public string TrangThai { get; set; } // "DangCho", "DaCoSach", "DaHuy", "HetHan"

        public int ThuTu { get; set; } // Thứ tự trong hàng đợi

        public string? GhiChu { get; set; }

        // Navigation properties
        [ForeignKey("ID_DocGia")]
        public virtual DocGia? DocGia { get; set; }

        [ForeignKey("ID_Sach")]
        public virtual Sach? Sach { get; set; }
    }

    // Enum cho trạng thái đặt chỗ
    public static class TrangThaiDatCho
    {
        public const string DangCho = "DangCho";
        public const string DaCoSach = "DaCoSach";
        public const string DaHuy = "DaHuy";
        public const string HetHan = "HetHan";
    }

    // Cấu hình cho hệ thống đặt chỗ
    public static class CauHinhDatCho
    {
        public const int SoNgayHetHan = 3; // Đặt chỗ hết hạn sau 3 ngày
        public const int SoLuongDatChoToiDa = 5; // Tối đa 5 sách được đặt chỗ cùng lúc
    }
} 