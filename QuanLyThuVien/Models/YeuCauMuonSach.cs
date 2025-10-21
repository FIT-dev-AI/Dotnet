using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyThuVien.Models
{
    // Enum để xác định loại yêu cầu
    public enum LoaiYeuCau
    {
        Muon, // Yêu cầu mượn sách
        Tra   // Yêu cầu trả sách
    }

    public class YeuCauMuonSach
    {
        [Key]
        public int ID_YeuCau { get; set; }

        [Required]
        public int ID_DocGia { get; set; }

        [Required]
        public int ID_Sach { get; set; }

        [Required]
        public LoaiYeuCau LoaiYeuCau { get; set; } = LoaiYeuCau.Muon; // Thêm thuộc tính loại yêu cầu

        [Required]
        [Range(1, 5, ErrorMessage = "Số lượng mượn phải từ 1 đến 5")]
        public int SoLuongMuon { get; set; }

        [Required]
        public DateTime NgayTaoYeuCau { get; set; } = DateTime.Now;

        [Required]
        public DateTime NgayMuonMongMuon { get; set; } // Ngày độc giả muốn mượn

        [Required]
        public DateTime NgayTraDuKien { get; set; } // Ngày dự kiến trả

        [StringLength(500)]
        public string? LyDoMuon { get; set; }

        [Required]
        [StringLength(50)]
        [Display(Name = "Trạng thái")]
        public string TrangThai { get; set; } = TrangThaiYeuCauMuon.ChoDuyet;

        public DateTime? NgayXuLy { get; set; }

        public int? ID_NguoiDuyet { get; set; } // ID của Admin hoặc ThuThu

        [StringLength(500)]
        public string? GhiChuDuyet { get; set; }

        public int? ID_PhieuMuon { get; set; } // Liên kết với PhieuMuon của yêu cầu MƯỢN sau khi duyệt

        // Dùng cho yêu cầu TRẢ SÁCH
        public int? ID_PhieuMuon_Tra { get; set; }
        public int? ID_Sach_Tra { get; set; }

        // Navigation properties
        [ForeignKey("ID_DocGia")]
        public virtual DocGia? DocGia { get; set; }

        [ForeignKey("ID_Sach")]
        public virtual Sach? Sach { get; set; }

        [ForeignKey("ID_NguoiDuyet")]
        public virtual TaiKhoan? NguoiDuyet { get; set; }

        [ForeignKey("ID_PhieuMuon")]
        public virtual PhieuMuon? PhieuMuon { get; set; }
        
        // Không tạo foreign key cho cặp ID_PhieuMuon_Tra, ID_Sach_Tra để tránh lỗi multiple cascade paths
        // Ta sẽ join thủ công trong controller.
        [NotMapped]
        public virtual CTPhieuMuon? CTPhieuMuon_Tra { get; set; }

        // Helper properties
        [NotMapped]
        public string TenTrangThai
        {
            get
            {
                return TrangThai switch
                {
                    TrangThaiYeuCauMuon.ChoDuyet => "Chờ duyệt",
                    TrangThaiYeuCauMuon.DaChapThuan => "Đã chấp thuận",
                    TrangThaiYeuCauMuon.BiTuChoi => "Bị từ chối",
                    TrangThaiYeuCauMuon.DaHuy => "Đã hủy",
                    TrangThaiYeuCauMuon.DaLapPhieu => "Đã lập phiếu mượn",
                    TrangThaiYeuCauMuon.QuaHan => "Quá hạn",
                    _ => "Không xác định"
                };
            }
        }

        [NotMapped]
        public string CssClass
        {
            get
            {
                return TrangThai switch
                {
                    TrangThaiYeuCauMuon.ChoDuyet => "warning",
                    TrangThaiYeuCauMuon.DaChapThuan => "success", 
                    TrangThaiYeuCauMuon.BiTuChoi => "danger",
                    TrangThaiYeuCauMuon.DaHuy => "secondary",
                    TrangThaiYeuCauMuon.DaLapPhieu => "primary",
                    TrangThaiYeuCauMuon.QuaHan => "dark",
                    _ => "light"
                };
            }
        }

        [NotMapped]
        public bool CoTheDuyet => TrangThai == TrangThaiYeuCauMuon.ChoDuyet;

        [NotMapped]
        public bool CoTheHuy => TrangThai == TrangThaiYeuCauMuon.ChoDuyet;
    }

    // Constants cho trạng thái yêu cầu mượn sách
    public static class TrangThaiYeuCauMuon
    {
        public const string ChoDuyet = "ChoDuyet";           // Chờ admin/thủ thư duyệt
        public const string DaChapThuan = "DaChapThuan";     // Đã chấp thuận, chờ lập phiếu mượn
        public const string BiTuChoi = "BiTuChoi";           // Bị từ chối
        public const string DaHuy = "DaHuy";                 // Độc giả hủy yêu cầu
        public const string DaLapPhieu = "DaLapPhieu";       // Đã lập phiếu mượn thành công
        public const string QuaHan = "QuaHan";               // Quá hạn ngày mượn mong muốn
    }

    // Cấu hình cho yêu cầu mượn sách
    public static class CauHinhYeuCauMuon
    {
        public const int SoLuongYeuCauToiDa = 3;             // Tối đa 3 yêu cầu cùng lúc
        public const int SoNgayMuonToiThieu = 1;             // Ít nhất 1 ngày sau khi tạo yêu cầu
        public const int SoNgayMuonToiDa = 7;                // Tối đa 7 ngày kể từ khi tạo yêu cầu
        public const int SoNgayMuonMacDinh = 14;             // Mặc định mượn 14 ngày
        public const int SoLuongMuonToiDa = 5;               // Tối đa 5 cuốn/yêu cầu
    }
} 