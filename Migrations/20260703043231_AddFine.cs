using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LibraryManagementEF.Migrations
{
    /// <inheritdoc />
    public partial class AddFine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Fine",
                table: "BorrowRecords",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Fine",
                table: "BorrowRecords");
        }
    }
}
