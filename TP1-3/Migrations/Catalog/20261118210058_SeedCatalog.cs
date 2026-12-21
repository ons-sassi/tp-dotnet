using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace tp.Migrations.Catalog
{
    /// <inheritdoc />
    public partial class SeedCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Genres",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Genres",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Genres",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Movies",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.Sql(
                """
                ALTER TABLE "Movies" DROP CONSTRAINT IF EXISTS "FK_Movies_Genres_GenreId";
                DROP INDEX IF EXISTS "IX_Movies_GenreId";

                ALTER TABLE "Genres" ALTER COLUMN "Id" DROP IDENTITY IF EXISTS;
                ALTER TABLE "Genres" ALTER COLUMN "Id" TYPE uuid USING
                    CASE "Id"
                        WHEN 1 THEN '84ca0bcd-082c-49cb-aa77-ea2f1f5f8285'::uuid
                        WHEN 2 THEN '79e6f638-d7e7-4f63-8365-f172cb925381'::uuid
                        WHEN 3 THEN '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c'::uuid
                    END;

                ALTER TABLE "Movies" ALTER COLUMN "GenreId" TYPE uuid USING
                    CASE "GenreId"
                        WHEN 1 THEN '84ca0bcd-082c-49cb-aa77-ea2f1f5f8285'::uuid
                        WHEN 2 THEN '79e6f638-d7e7-4f63-8365-f172cb925381'::uuid
                        WHEN 3 THEN '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c'::uuid
                        ELSE '84ca0bcd-082c-49cb-aa77-ea2f1f5f8285'::uuid
                    END;
                ALTER TABLE "Movies" ALTER COLUMN "GenreId" SET NOT NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Movies_GenreId",
                table: "Movies",
                column: "GenreId");

            migrationBuilder.AddForeignKey(
                name: "FK_Movies_Genres_GenreId",
                table: "Movies",
                column: "GenreId",
                principalTable: "Genres",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.InsertData(
                table: "Genres",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { new Guid("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c"), "Science-fiction" },
                    { new Guid("79e6f638-d7e7-4f63-8365-f172cb925381"), "Drame" },
                    { new Guid("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285"), "Action" }
                });

            migrationBuilder.InsertData(
                table: "Movies",
                columns: new[] { "Id", "GenreId", "IsAvailable", "Name" },
                values: new object[,]
                {
                    { 1, new Guid("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c"), true, "Inception" },
                    { 2, new Guid("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285"), true, "Gladiator" },
                    { 3, new Guid("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c"), true, "Interstellar" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Genres",
                keyColumn: "Id",
                keyValue: new Guid("79e6f638-d7e7-4f63-8365-f172cb925381"));

            migrationBuilder.DeleteData(
                table: "Movies",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Movies",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Movies",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Genres",
                keyColumn: "Id",
                keyValue: new Guid("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c"));

            migrationBuilder.DeleteData(
                table: "Genres",
                keyColumn: "Id",
                keyValue: new Guid("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285"));

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Movies",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<int>(
                name: "GenreId",
                table: "Movies",
                type: "integer",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<int>(
                name: "Id",
                table: "Genres",
                type: "integer",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid")
                .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

            migrationBuilder.InsertData(
                table: "Genres",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Action" },
                    { 2, "Drame" },
                    { 3, "Comédie" }
                });
        }
    }
}
