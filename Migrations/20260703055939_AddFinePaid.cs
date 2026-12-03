using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LibraryManagementEF.Migrations
{
    /// <inheritdoc />
    public partial class AddFinePaid : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsFinePaid",
                table: "BorrowRecords",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsFinePaid",
                table: "BorrowRecords");
        }
    }
}
