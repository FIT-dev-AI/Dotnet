using System.ComponentModel.DataAnnotations;

namespace QuanLyThuVien.Models
{
    public class RegisterViewModel
    {
        [Required]
        public string TenDocGia { get; set; }

        [Required]
        public string GioiTinh { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime NgaySinh { get; set; }

        [Required]
        public string SoCCCD { get; set; }

        [Required]
        public string DiaChi { get; set; }

        [Required]
        [Phone]
        public string SDT { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        public string TenDangNhap { get; set; }

        [Required]
        [DataType(DataType.Password)]
        public string MatKhau { get; set; }

        [DataType(DataType.Password)]
        [Compare("MatKhau")]
        public string ConfirmPassword { get; set; }
    }
} 