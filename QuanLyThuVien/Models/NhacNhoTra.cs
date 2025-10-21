using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyThuVien.Models
{
    public class NhacNhoTra
    {
        [Key]
        public int ID_NhacNho { get; set; }
        
        // Foreign keys
        public int ID_PhieuMuon { get; set; }
        [ForeignKey("ID_PhieuMuon")]
        public PhieuMuon PhieuMuon { get; set; }
        
        public int ID_DocGia { get; set; }
        [ForeignKey("ID_DocGia")]
        public DocGia DocGia { get; set; }
        
        public DateTime NgayNhacNho { get; set; }
        
        public string LoaiNhacNho { get; set; } // "SapHetHan", "QuaHan1Ngay", "QuaHan3Ngay", "QuaHan7Ngay"
        
        public string NoiDung { get; set; }
        
        public bool DaGui { get; set; } = false;
        
        public DateTime? NgayGui { get; set; }
        
        public string PhuongThucGui { get; set; } // "ThongBao", "Email", "SMS"
        
        public string TrangThai { get; set; } // "ChuaGui", "DaGui", "ThatBai"
        
        public string GhiChu { get; set; }
    }
} 