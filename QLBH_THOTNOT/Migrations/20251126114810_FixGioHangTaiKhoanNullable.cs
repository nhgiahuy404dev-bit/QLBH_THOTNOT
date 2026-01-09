using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QLBH_THOTNOT.Migrations
{
    /// <inheritdoc />
    public partial class FixGioHangTaiKhoanNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaDonHang",
                table: "GioHang");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MaDonHang",
                table: "GioHang",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }
    }
}
