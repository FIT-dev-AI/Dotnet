using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyThuVien.Migrations
{
    /// <inheritdoc />
    public partial class AddLoaiYeuCauToYeuCauMuonSach : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "YeuCauTraSaches");

            migrationBuilder.DropColumn(
                name: "ID_CTPhieuMuon",
                table: "CTPhieuMuon");

            migrationBuilder.AddColumn<int>(
                name: "LoaiYeuCau",
                table: "YeuCauMuonSaches",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LoaiYeuCau",
                table: "YeuCauMuonSaches");

            migrationBuilder.AddColumn<int>(
                name: "ID_CTPhieuMuon",
                table: "CTPhieuMuon",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "YeuCauTraSaches",
                columns: table => new
                {
                    ID_YeuCauTra = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    ID_DocGia = table.Column<int>(type: "int", nullable: false),
                    ID_NguoiXuLy = table.Column<int>(type: "int", nullable: true),
                    ID_PhieuMuon = table.Column<int>(type: "int", nullable: false),
                    ID_Sach = table.Column<int>(type: "int", nullable: false),
                    GhiChuDocGia = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    GhiChuXuLy = table.Column<string>(type: "longtext", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    NgayHenTra = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    NgayTaoYeuCau = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    NgayXuLy = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    TrangThai = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YeuCauTraSaches", x => x.ID_YeuCauTra);
                    table.ForeignKey(
                        name: "FK_YeuCauTraSaches_DocGias_ID_DocGia",
                        column: x => x.ID_DocGia,
                        principalTable: "DocGias",
                        principalColumn: "ID_DocGia",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_YeuCauTraSaches_PhieuMuons_ID_PhieuMuon",
                        column: x => x.ID_PhieuMuon,
                        principalTable: "PhieuMuons",
                        principalColumn: "ID_PhieuMuon",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_YeuCauTraSaches_Saches_ID_Sach",
                        column: x => x.ID_Sach,
                        principalTable: "Saches",
                        principalColumn: "ID_Sach",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_YeuCauTraSaches_ThuThus_ID_NguoiXuLy",
                        column: x => x.ID_NguoiXuLy,
                        principalTable: "ThuThus",
                        principalColumn: "ID_ThuThu");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauTraSaches_ID_DocGia",
                table: "YeuCauTraSaches",
                column: "ID_DocGia");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauTraSaches_ID_NguoiXuLy",
                table: "YeuCauTraSaches",
                column: "ID_NguoiXuLy");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauTraSaches_ID_PhieuMuon",
                table: "YeuCauTraSaches",
                column: "ID_PhieuMuon");

            migrationBuilder.CreateIndex(
                name: "IX_YeuCauTraSaches_ID_Sach",
                table: "YeuCauTraSaches",
                column: "ID_Sach");
        }
    }
}
