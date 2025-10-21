using System.Collections.Generic;

namespace QuanLyThuVien.Models
{
    public class DocGiaDashboardViewModel
    {
        public DocGia DocGia { get; set; }
        public TheThuVien TheThuVien { get; set; }
        public int SachDangMuonCount { get; set; }
        public int SachQuaHanCount { get; set; }
    }
} 