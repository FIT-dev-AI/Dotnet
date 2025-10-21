using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyThuVien.Migrations
{
    public partial class AddThongBaoTables : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CauHinhThongBaos",
                columns: table => new
                {
                    ID_CauHinh = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    TenCauHinh = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    GiaTri = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    MoTa = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    NguoiCapNhat = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CauHinhThongBaos", x => x.ID_CauHinh);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "NhacNhoTras",
                columns: table => new
                {
                    ID_NhacNho = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    ID_PhieuMuon = table.Column<int>(type: "int", nullable: false),
                    ID_DocGia = table.Column<int>(type: "int", nullable: false),
                    NgayNhacNho = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    LoaiNhacNho = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    NoiDung = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    DaGui = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    NgayGui = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    PhuongThucGui = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    TrangThai = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    GhiChu = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhacNhoTras", x => x.ID_NhacNho);
                    table.ForeignKey(
                        name: "FK_NhacNhoTras_DocGias_ID_DocGia",
                        column: x => x.ID_DocGia,
                        principalTable: "DocGias",
                        principalColumn: "ID_DocGia",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_NhacNhoTras_PhieuMuons_ID_PhieuMuon",
                        column: x => x.ID_PhieuMuon,
                        principalTable: "PhieuMuons",
                        principalColumn: "ID_PhieuMuon",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "ThongBaos",
                columns: table => new
                {
                    ID_ThongBao = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    TieuDe = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    NoiDung = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    NgayTao = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    DaDoc = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    LoaiThongBao = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    MucDo = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ID_DocGia = table.Column<int>(type: "int", nullable: false),
                    ID_PhieuMuon = table.Column<int>(type: "int", nullable: true),
                    ID_Sach = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThongBaos", x => x.ID_ThongBao);
                    table.ForeignKey(
                        name: "FK_ThongBaos_DocGias_ID_DocGia",
                        column: x => x.ID_DocGia,
                        principalTable: "DocGias",
                        principalColumn: "ID_DocGia",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ThongBaos_PhieuMuons_ID_PhieuMuon",
                        column: x => x.ID_PhieuMuon,
                        principalTable: "PhieuMuons",
                        principalColumn: "ID_PhieuMuon");
                    table.ForeignKey(
                        name: "FK_ThongBaos_Saches_ID_Sach",
                        column: x => x.ID_Sach,
                        principalTable: "Saches",
                        principalColumn: "ID_Sach");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_NhacNhoTras_ID_DocGia",
                table: "NhacNhoTras",
                column: "ID_DocGia");

            migrationBuilder.CreateIndex(
                name: "IX_NhacNhoTras_ID_PhieuMuon",
                table: "NhacNhoTras",
                column: "ID_PhieuMuon");

            migrationBuilder.CreateIndex(
                name: "IX_ThongBaos_ID_DocGia",
                table: "ThongBaos",
                column: "ID_DocGia");

            migrationBuilder.CreateIndex(
                name: "IX_ThongBaos_ID_PhieuMuon",
                table: "ThongBaos",
                column: "ID_PhieuMuon");

            migrationBuilder.CreateIndex(
                name: "IX_ThongBaos_ID_Sach",
                table: "ThongBaos",
                column: "ID_Sach");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CauHinhThongBaos");

            migrationBuilder.DropTable(
                name: "NhacNhoTras");

            migrationBuilder.DropTable(
                name: "ThongBaos");
        }
    }
}
