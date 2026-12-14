using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Plandayim.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddApplicationBusinessDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "BusinessApplications",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CategoryIds",
                table: "BusinessApplications",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<long>(
                name: "CityId",
                table: "BusinessApplications",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "DistrictId",
                table: "BusinessApplications",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "PrimaryCategoryId",
                table: "BusinessApplications",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ServiceAreaDistrictIds",
                table: "BusinessApplications",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Address",
                table: "BusinessApplications");

            migrationBuilder.DropColumn(
                name: "CategoryIds",
                table: "BusinessApplications");

            migrationBuilder.DropColumn(
                name: "CityId",
                table: "BusinessApplications");

            migrationBuilder.DropColumn(
                name: "DistrictId",
                table: "BusinessApplications");

            migrationBuilder.DropColumn(
                name: "PrimaryCategoryId",
                table: "BusinessApplications");

            migrationBuilder.DropColumn(
                name: "ServiceAreaDistrictIds",
                table: "BusinessApplications");
        }
    }
}
