using System.ComponentModel.DataAnnotations;

namespace QuanLyThuVien.Models
{
    public class CauHinhThongBao
    {
        [Key]
        public int ID_CauHinh { get; set; }
        
        public string TenCauHinh { get; set; }
        
        public string GiaTri { get; set; }
        
        public string MoTa { get; set; }
        
        public DateTime NgayCapNhat { get; set; } = DateTime.Now;
        
        public string NguoiCapNhat { get; set; }
    }
    
    // Class để định nghĩa các cấu hình mặc định
    public static class ThongBaoConfig
    {
        public const string SO_NGAY_NHAC_TRUOC_HET_HAN = "SoNgayNhacTruocHetHan";
        public const string SO_NGAY_NHAC_SAU_QUA_HAN = "SoNgayNhacSauQuaHan";
        public const string BAT_THONG_BAO_EMAIL = "BatThongBaoEmail";
        public const string BAT_THONG_BAO_SMS = "BatThongBaoSMS";
        public const string EMAIL_TEMPLATE_NHAC_TRA = "EmailTemplateNhacTra";
        public const string EMAIL_TEMPLATE_QUA_HAN = "EmailTemplateQuaHan";
        public const string SMTP_SERVER = "SmtpServer";
        public const string SMTP_PORT = "SmtpPort";
        public const string EMAIL_USERNAME = "EmailUsername";
        public const string EMAIL_PASSWORD = "EmailPassword";
    }
} 