using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using QuanLyThuVien.Data;

namespace QuanLyThuVien.Models
{
    public class PhieuMuon
    {
        private int _ID_PhieuMuon;
        private DateTime _NgayTaoPhieu;
        private DateTime _NgayHenTra;
        private string _GhiChuMuon;

        private int _ID_ThuThu;
        private ThuThu _ThuThu;

        private int _ID_The;
        private TheThuVien _TheThuVien;
        
        private string _TrangThai = TrangThaiPhieuMuon.DangMuon; // Thêm TrangThai tổng thể

        private ICollection<CTPhieuMuon> _CTPhieuMuon;

        [Key]
        public int ID_PhieuMuon { get => _ID_PhieuMuon; set => _ID_PhieuMuon = value; }
        public DateTime NgayTaoPhieu { get => _NgayTaoPhieu; set => _NgayTaoPhieu = DateTime.Now; }
        public DateTime NgayHenTra { get => _NgayHenTra; set => _NgayHenTra = value; }

        public int ID_ThuThu { get => _ID_ThuThu; set => _ID_ThuThu = value; }
        [ForeignKey("ID_ThuThu")]
        public ThuThu ThuThu { get => _ThuThu; set => _ThuThu = value; }

        public int ID_The { get => _ID_The; set => _ID_The = value; }
        [ForeignKey("ID_The")]
        public TheThuVien TheThuVien { get => _TheThuVien; set => _TheThuVien = value; }

        // Thêm TrangThai cho phiếu mượn
        [Required]
        [StringLength(20)]
        public string TrangThai { get => _TrangThai; set => _TrangThai = value; }
        
        // Property NgayTra để support gia hạn
        public DateTime NgayTra 
        { 
            get => NgayHenTra; 
            set => NgayHenTra = value; 
        }
        
        // Helper property để lấy ID_DocGia
        [NotMapped]
        public int ID_DocGia 
        { 
            get 
            {
                // Tìm DocGia thông qua TheThuVien.DocGias
                return TheThuVien?.DocGias?.FirstOrDefault()?.ID_DocGia ?? 0;
            }
        }

        public ICollection<CTPhieuMuon> CTPhieuMuon { get => _CTPhieuMuon; set => _CTPhieuMuon = value; }
        public string GhiChuMuon { get => _GhiChuMuon; set => _GhiChuMuon = value; }
        
        // Helper method để cập nhật trạng thái dựa trên CTPhieuMuon
        public void CapNhatTrangThai()
        {
            if (CTPhieuMuon == null || !CTPhieuMuon.Any())
            {
                TrangThai = TrangThaiPhieuMuon.DangMuon;
                return;
            }
            
            var allReturned = CTPhieuMuon.All(ct => ct.TrangThai == TrangThaiCTPhieuMuon.DaTra);
            TrangThai = allReturned ? TrangThaiPhieuMuon.DaTra : TrangThaiPhieuMuon.DangMuon;
            
            // Kiểm tra quá hạn
            if (TrangThai == TrangThaiPhieuMuon.DangMuon && DateTime.Now > NgayHenTra)
            {
                TrangThai = TrangThaiPhieuMuon.QuaHan;
            }
        }
    }
    
    // Constants cho trạng thái PhieuMuon
    public static class TrangThaiPhieuMuon
    {
        public const string DangMuon = "DangMuon";
        public const string DaTra = "DaTra";
        public const string QuaHan = "QuaHan";
    }
}
