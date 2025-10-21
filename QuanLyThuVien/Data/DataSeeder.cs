using QuanLyThuVien.Models;
using QuanLyThuVien.Services;

namespace QuanLyThuVien.Data
{
    public static class DataSeeder
    {
        public static void SeedData(ApplicationDbContext context)
        {
            // Nếu đã có dữ liệu thì không seed
            if (context.TaiKhoans.Any())
            {
                return;
            }

            // 1. Seed TaiKhoan
            var taiKhoans = new List<TaiKhoan>
            {
                new TaiKhoan { TenDangNhap = "admin", MatKhau = PasswordHelper.HashPassword("123456"), VaiTro = "Admin" },
                new TaiKhoan { TenDangNhap = "thuthu1", MatKhau = PasswordHelper.HashPassword("123456"), VaiTro = "Thủ thư" },
                new TaiKhoan { TenDangNhap = "thuthu2", MatKhau = PasswordHelper.HashPassword("123456"), VaiTro = "Thủ thư" },
                new TaiKhoan { TenDangNhap = "docgia1", MatKhau = PasswordHelper.HashPassword("123456"), VaiTro = "Độc giả" },
                new TaiKhoan { TenDangNhap = "docgia2", MatKhau = PasswordHelper.HashPassword("123456"), VaiTro = "Độc giả" },
                new TaiKhoan { TenDangNhap = "docgia3", MatKhau = PasswordHelper.HashPassword("123456"), VaiTro = "Độc giả" }
            };
            context.TaiKhoans.AddRange(taiKhoans);
            context.SaveChanges();

            // 2. Seed TheLoai
            var theLoais = new List<TheLoai>
            {
                new TheLoai { TenTheLoai = "Văn học" },
                new TheLoai { TenTheLoai = "Khoa học" },
                new TheLoai { TenTheLoai = "Lịch sử" },
                new TheLoai { TenTheLoai = "Triết học" },
                new TheLoai { TenTheLoai = "Kinh tế" },
                new TheLoai { TenTheLoai = "Công nghệ thông tin" },
                new TheLoai { TenTheLoai = "Y học" },
                new TheLoai { TenTheLoai = "Nghệ thuật" },
                new TheLoai { TenTheLoai = "Thể thao" },
                new TheLoai { TenTheLoai = "Ngoại ngữ" }
            };
            context.TheLoais.AddRange(theLoais);
            context.SaveChanges();

            // 3. Seed TacGia
            var tacGias = new List<TacGia>
            {
                new TacGia { TenTacGia = "Nguyễn Du", QuocGia = "Việt Nam" },
                new TacGia { TenTacGia = "Tô Hoài", QuocGia = "Việt Nam" },
                new TacGia { TenTacGia = "Nam Cao", QuocGia = "Việt Nam" },
                new TacGia { TenTacGia = "Vũ Trọng Phụng", QuocGia = "Việt Nam" },
                new TacGia { TenTacGia = "Ngô Tất Tố", QuocGia = "Việt Nam" },
                new TacGia { TenTacGia = "Antoine de Saint-Exupéry", QuocGia = "Pháp" },
                new TacGia { TenTacGia = "Victor Hugo", QuocGia = "Pháp" },
                new TacGia { TenTacGia = "William Shakespeare", QuocGia = "Anh" },
                new TacGia { TenTacGia = "Leo Tolstoy", QuocGia = "Nga" },
                new TacGia { TenTacGia = "Haruki Murakami", QuocGia = "Nhật Bản" }
            };
            context.TacGias.AddRange(tacGias);
            context.SaveChanges();

            // 4. Seed TheThuVien
            var theThuViens = new List<TheThuVien>
            {
                new TheThuVien { NgayBD = new DateTime(2024, 1, 1), NgayHetHan = new DateTime(2024, 12, 31), GhiChu = "Thẻ thư viện năm 2024" },
                new TheThuVien { NgayBD = new DateTime(2024, 1, 1), NgayHetHan = new DateTime(2024, 12, 31), GhiChu = "Thẻ thư viện năm 2024" },
                new TheThuVien { NgayBD = new DateTime(2024, 1, 1), NgayHetHan = new DateTime(2024, 12, 31), GhiChu = "Thẻ thư viện năm 2024" },
                new TheThuVien { NgayBD = new DateTime(2024, 1, 1), NgayHetHan = new DateTime(2024, 12, 31), GhiChu = "Thẻ thư viện năm 2024" },
                new TheThuVien { NgayBD = new DateTime(2024, 1, 1), NgayHetHan = new DateTime(2024, 12, 31), GhiChu = "Thẻ thư viện năm 2024" }
            };
            context.TheThuViens.AddRange(theThuViens);
            context.SaveChanges();

            // 5. Seed ThuThu
            var thuThus = new List<ThuThu>
            {
                new ThuThu 
                { 
                    TenThuThu = "Nguyễn Văn An", 
                    GioiTinh = "Nam", 
                    NgaySinh = new DateTime(1985, 5, 15), 
                    SDT = "0123456789", 
                    Email = "thuthu1@gmail.com", 
                    ID_TaiKhoan = 2 
                },
                new ThuThu 
                { 
                    TenThuThu = "Trần Thị Bình", 
                    GioiTinh = "Nữ", 
                    NgaySinh = new DateTime(1990, 8, 20), 
                    SDT = "0987654321", 
                    Email = "thuthu2@gmail.com", 
                    ID_TaiKhoan = 3 
                }
            };
            context.ThuThus.AddRange(thuThus);
            context.SaveChanges();

            // 6. Seed DocGia
            var docGias = new List<DocGia>
            {
                new DocGia 
                { 
                    TenDocGia = "Nguyễn Thị Cẩm", 
                    GioiTinh = "Nữ", 
                    NgaySinh = new DateTime(1995, 3, 10), 
                    DiaChi = "Hà Nội", 
                    SDT = "0111222333", 
                    Email = "docgia1@gmail.com", 
                    SoCCCD = "001095012345", 
                    ID_The = 1, 
                    ID_TaiKhoan = 4 
                },
                new DocGia 
                { 
                    TenDocGia = "Lê Văn Dũng", 
                    GioiTinh = "Nam", 
                    NgaySinh = new DateTime(1992, 7, 25), 
                    DiaChi = "Hồ Chí Minh", 
                    SDT = "0444555666", 
                    Email = "docgia2@gmail.com", 
                    SoCCCD = "001092054321", 
                    ID_The = 2, 
                    ID_TaiKhoan = 5 
                },
                new DocGia 
                { 
                    TenDocGia = "Phạm Thị Hoa", 
                    GioiTinh = "Nữ", 
                    NgaySinh = new DateTime(1998, 12, 5), 
                    DiaChi = "Đà Nẵng", 
                    SDT = "0777888999", 
                    Email = "docgia3@gmail.com", 
                    SoCCCD = "001098067890", 
                    ID_The = 3, 
                    ID_TaiKhoan = 6 
                }
            };
            context.DocGias.AddRange(docGias);
            context.SaveChanges();

            // 7. Seed Sach
            var saches = new List<Sach>
            {
                // Sách lập trình và công nghệ
                new Sach("Java Core", new DateTime(2024, 1, 15), 150000, 10, "/Images/Books/javacore.jpg", 6, 6),
                new Sach("Lập trình PHP căn bản", new DateTime(2024, 1, 20), 120000, 15, "/Images/Books/laprrinhphpcanban-1.jpg", 7, 6),
                new Sach("Learning JavaScript", new DateTime(2024, 1, 25), 180000, 12, "/Images/Books/learningjavascript.jpg", 8, 6),
                new Sach("MATLAB ứng dụng trong viễn thông", new DateTime(2024, 2, 1), 200000, 8, "/Images/Books/matlabungdungtrongvienthong.jpg", 9, 6),
                new Sach("Quản trị hệ điều hành Linux", new DateTime(2024, 2, 5), 160000, 20, "/Images/Books/quantrihedieuhanhlinux.jpg", 10, 6),
                new Sach("Giáo trình Unix", new DateTime(2024, 2, 10), 140000, 18, "/Images/Books/giao-trinh-unix.jpg", 1, 6),
                new Sach("Các giải pháp lập trình C", new DateTime(2024, 2, 15), 130000, 15, "/Images/Books/cacgiaiphaplaptrinhc.jpg", 2, 6),
                new Sach("Tự học sử dụng Linux", new DateTime(2024, 2, 20), 110000, 25, "/Images/Books/14376-tu-hoc-su-dung-linux-1.jpg", 3, 6),
                new Sach("Web Developer - Thiết kế và phát triển website", new DateTime(2024, 2, 25), 170000, 12, "/Images/Books/14364-web-developer-thiet-ke-va-phat-trien-website-1.jpg", 4, 6),
                new Sach("Biên dịch nhân Linux", new DateTime(2024, 3, 1), 190000, 8, "/Images/Books/14367-bien-dich-nhan-linux-1.jpg", 5, 6),
                new Sach("Tổng hợp kiến thức Java căn bản", new DateTime(2024, 3, 5), 135000, 20, "/Images/Books/14359-tong-hop-kien-thuc-java-can-ban-1.jpg", 6, 6),
                new Sach("Tổng hợp kiến thức PHP căn bản", new DateTime(2024, 3, 10), 125000, 16, "/Images/Books/14360-tong-hop-kien-thuc-php-can-ban-1.jpg", 7, 6),
                
                // Sách kỹ năng sống và phát triển bản thân
                new Sach("Đắc Nhân Tâm", new DateTime(2024, 3, 15), 90000, 30, "/Images/Books/dacnhantam.jpg", 8, 4),
                new Sach("Đời thay đổi khi chúng ta thay đổi", new DateTime(2024, 3, 20), 85000, 25, "/Images/Books/doithaydoikhichungtathaydoi.jpg", 9, 4),
                new Sach("Cách nghĩ để thành công", new DateTime(2024, 3, 25), 95000, 22, "/Images/Books/cachnghidethanhcong.jpg", 10, 4),
                new Sach("Nhà Giả Kim", new DateTime(2024, 4, 1), 80000, 35, "/Images/Books/NhaGiaKim.jpg", 1, 1)
            };
            context.Saches.AddRange(saches);
            context.SaveChanges();

            // 8. Seed PhieuMuon
            var phieuMuons = new List<PhieuMuon>
            {
                new PhieuMuon 
                { 
                    NgayTaoPhieu = new DateTime(2024, 3, 15), 
                    NgayHenTra = new DateTime(2024, 4, 15), 
                    ID_ThuThu = 1, 
                    ID_The = 1, 
                    GhiChuMuon = "Mượn sách đọc tại nhà",
                    TrangThai = TrangThaiPhieuMuon.DangMuon
                },
                new PhieuMuon 
                { 
                    NgayTaoPhieu = new DateTime(2024, 3, 20), 
                    NgayHenTra = new DateTime(2024, 4, 20), 
                    ID_ThuThu = 2, 
                    ID_The = 2, 
                    GhiChuMuon = "Mượn sách làm báo cáo",
                    TrangThai = TrangThaiPhieuMuon.DaTra
                },
                new PhieuMuon 
                { 
                    NgayTaoPhieu = new DateTime(2024, 3, 25), 
                    NgayHenTra = new DateTime(2024, 4, 25), 
                    ID_ThuThu = 1, 
                    ID_The = 3, 
                    GhiChuMuon = "Mượn sách tham khảo",
                    TrangThai = TrangThaiPhieuMuon.DangMuon
                }
            };
            context.PhieuMuons.AddRange(phieuMuons);
            context.SaveChanges();

            // 9. Seed CTPhieuMuon
            var ctPhieuMuons = new List<CTPhieuMuon>
            {
                new CTPhieuMuon(1, 1, 2, TrangThaiCTPhieuMuon.DangMuon, null, "Chưa trả"),
                new CTPhieuMuon(1, 2, 1, TrangThaiCTPhieuMuon.DangMuon, null, "Chưa trả"),
                new CTPhieuMuon(2, 3, 1, TrangThaiCTPhieuMuon.DaTra, DateTime.Now.AddDays(-2), "Đã trả"),
                new CTPhieuMuon(3, 4, 3, TrangThaiCTPhieuMuon.DangMuon, null, "Chưa trả"),
                new CTPhieuMuon(4, 5, 1, TrangThaiCTPhieuMuon.DangMuon, null, "Chưa trả"),
                new CTPhieuMuon(5, 6, 2, TrangThaiCTPhieuMuon.DangMuon, null, "Chưa trả")
            };
            context.CTPhieuMuon.AddRange(ctPhieuMuons);
            context.SaveChanges();
        }
    }
} 