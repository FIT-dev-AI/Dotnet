using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyThuVien.Migrations
{
    /// <inheritdoc />
    public partial class UpdateYeuCauTraSachFKs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ID_PhieuMuon_Tra",
                table: "YeuCauMuonSaches",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ID_Sach_Tra",
                table: "YeuCauMuonSaches",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ID_PhieuMuon_Tra",
                table: "YeuCauMuonSaches");

            migrationBuilder.DropColumn(
                name: "ID_Sach_Tra",
                table: "YeuCauMuonSaches");
        }
    }
}
