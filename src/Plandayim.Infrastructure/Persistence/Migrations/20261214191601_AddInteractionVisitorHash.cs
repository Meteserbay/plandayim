using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plandayim.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInteractionVisitorHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "VisitorHash",
                table: "BusinessInteractions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BusinessInteractions_BusinessId_Type_VisitorHash",
                table: "BusinessInteractions",
                columns: new[] { "BusinessId", "Type", "VisitorHash" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BusinessInteractions_BusinessId_Type_VisitorHash",
                table: "BusinessInteractions");

            migrationBuilder.DropColumn(
                name: "VisitorHash",
                table: "BusinessInteractions");
        }
    }
}
