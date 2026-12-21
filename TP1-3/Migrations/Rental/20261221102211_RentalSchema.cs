using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace tp.Migrations.Rental
{
    /// <inheritdoc />
    public partial class RentalSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "rental");

            migrationBuilder.RenameTable(
                name: "Rentals",
                newName: "Rentals",
                newSchema: "rental");

            migrationBuilder.RenameTable(
                name: "MembershipTypes",
                newName: "MembershipTypes",
                newSchema: "rental");

            migrationBuilder.RenameTable(
                name: "Customers",
                newName: "Customers",
                newSchema: "rental");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameTable(
                name: "Rentals",
                schema: "rental",
                newName: "Rentals");

            migrationBuilder.RenameTable(
                name: "MembershipTypes",
                schema: "rental",
                newName: "MembershipTypes");

            migrationBuilder.RenameTable(
                name: "Customers",
                schema: "rental",
                newName: "Customers");
        }
    }
}
