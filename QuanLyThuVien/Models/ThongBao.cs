using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyThuVien.Models
{
    public class ThongBao
    {
        [Key]
        public int ID_ThongBao { get; set; }
        
        [Required]
        public string TieuDe { get; set; }
        
        [Required]
        public string NoiDung { get; set; }
        
        public DateTime NgayTao { get; set; } = DateTime.Now;
        
        public bool DaDoc { get; set; } = false;
        
        public string LoaiThongBao { get; set; } // "SapHetHan", "QuaHan", "GiaHan", "ThongTin", "CanhBao"
        
        public string MucDo { get; set; } // "Thong", "Quan Trong", "Khan Cap"
        
        // Foreign key
        public int ID_DocGia { get; set; }
        [ForeignKey("ID_DocGia")]
        public DocGia DocGia { get; set; }
        
        // Thông tin liên quan (nếu có)
        public int? ID_PhieuMuon { get; set; }
        [ForeignKey("ID_PhieuMuon")]
        public PhieuMuon? PhieuMuon { get; set; }
        
        public int? ID_Sach { get; set; }
        [ForeignKey("ID_Sach")]
        public Sach? Sach { get; set; }
    }

    public static class MucDoThongBao
    {
        public const string Thuong = "Thường";
        public const string QuanTrong = "Quan Trọng";
        public const string KhanCap = "Khẩn Cấp";
    }
} 