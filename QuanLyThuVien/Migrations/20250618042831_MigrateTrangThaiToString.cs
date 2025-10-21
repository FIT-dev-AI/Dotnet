using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyThuVien.Migrations
{
    public partial class MigrateTrangThaiToString : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "NgayTra",
                table: "PhieuMuons",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "TrangThai",
                table: "PhieuMuons",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "DangMuon")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.Sql("UPDATE PhieuMuons SET NgayTra = NgayHenTra WHERE NgayTra = '0001-01-01 00:00:00'");

            migrationBuilder.AddColumn<string>(
                name: "TrangThai_New",
                table: "CTPhieuMuon",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "DangMuon")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.Sql(@"
                UPDATE CTPhieuMuon 
                SET TrangThai_New = CASE 
                    WHEN TrangThai = 0 THEN 'DangMuon'
                    WHEN TrangThai = 1 THEN 'DaTra'
                    ELSE 'DangMuon'
                END
            ");

            migrationBuilder.DropColumn(
                name: "TrangThai",
                table: "CTPhieuMuon");

            migrationBuilder.RenameColumn(
                name: "TrangThai_New",
                table: "CTPhieuMuon",
                newName: "TrangThai");

            migrationBuilder.CreateTable(
                name: "DatChos",
                columns: table => new
                {
                    ID_DatCho = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    ID_DocGia = table.Column<int>(type: "int", nullable: false),
                    ID_Sach = table.Column<int>(type: "int", nullable: false),
                    NgayDat = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    NgayHetHan = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    TrangThai = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    ThuTu = table.Column<int>(type: "int", nullable: false),
                    GhiChu = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatChos", x => x.ID_DatCho);
                    table.ForeignKey(
                        name: "FK_DatChos_DocGias_ID_DocGia",
                        column: x => x.ID_DocGia,
                        principalTable: "DocGias",
                        principalColumn: "ID_DocGia",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DatChos_Saches_ID_Sach",
                        column: x => x.ID_Sach,
                        principalTable: "Saches",
                        principalColumn: "ID_Sach",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "GiaHans",
                columns: table => new
                {
                    ID_GiaHan = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    ID_PhieuMuon = table.Column<int>(type: "int", nullable: false),
                    NgayGiaHan = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    NgayTraCu = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    NgayTraMoi = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    SoLanGiaHan = table.Column<int>(type: "int", nullable: false),
                    ID_NguoiDuyet = table.Column<int>(type: "int", nullable: false),
                    LyDo = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    GhiChu = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GiaHans", x => x.ID_GiaHan);
                    table.ForeignKey(
                        name: "FK_GiaHans_PhieuMuons_ID_PhieuMuon",
                        column: x => x.ID_PhieuMuon,
                        principalTable: "PhieuMuons",
                        principalColumn: "ID_PhieuMuon",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_GiaHans_TaiKhoans_ID_NguoiDuyet",
                        column: x => x.ID_NguoiDuyet,
                        principalTable: "TaiKhoans",
                        principalColumn: "ID_TaiKhoan",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_DatChos_ID_DocGia",
                table: "DatChos",
                column: "ID_DocGia");

            migrationBuilder.CreateIndex(
                name: "IX_DatChos_ID_Sach",
                table: "DatChos",
                column: "ID_Sach");

            migrationBuilder.CreateIndex(
                name: "IX_GiaHans_ID_NguoiDuyet",
                table: "GiaHans",
                column: "ID_NguoiDuyet");

            migrationBuilder.CreateIndex(
                name: "IX_GiaHans_ID_PhieuMuon",
                table: "GiaHans",
                column: "ID_PhieuMuon");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DatChos");

            migrationBuilder.DropTable(
                name: "GiaHans");

            migrationBuilder.DropColumn(
                name: "NgayTra",
                table: "PhieuMuons");

            migrationBuilder.DropColumn(
                name: "TrangThai",
                table: "PhieuMuons");

            migrationBuilder.AlterColumn<int>(
                name: "TrangThai",
                table: "CTPhieuMuon",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(string),
                oldType: "longtext",
                oldNullable: true)
                .OldAnnotation("MySql:CharSet", "utf8mb4");
        }
    }
}
