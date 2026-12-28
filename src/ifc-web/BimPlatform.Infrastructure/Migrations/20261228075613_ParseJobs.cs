using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BimPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ParseJobs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LongName",
                table: "IfcElements",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tag",
                table: "IfcElements",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ParseJobs",
                columns: table => new
                {
                    VersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Position = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    Runs = table.Column<int>(type: "integer", nullable: false),
                    RunId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParseJobs", x => x.VersionId);
                    table.ForeignKey(
                        name: "FK_ParseJobs_ModelVersions_VersionId",
                        column: x => x.VersionId,
                        principalTable: "ModelVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IfcElements_ModelId_Tag",
                table: "IfcElements",
                columns: new[] { "ModelId", "Tag" });

            migrationBuilder.CreateIndex(
                name: "IX_ParseJobs_Position",
                table: "ParseJobs",
                column: "Position",
                unique: true);

            // Versions whose reading was not over when the server was updated.
            migrationBuilder.Sql("""
                INSERT INTO "ParseJobs" ("VersionId", "Runs")
                SELECT "Id", 0 FROM "ModelVersions" WHERE "Status" IN ('Uploaded', 'Parsing')
                ORDER BY "CreatedAt", "Number", "Id"
                """);

            // Older messages show folders of the server and texts of the database.
            migrationBuilder.Sql("""
                UPDATE "ModelVersions" SET "ParseErrorMessage" = CASE WHEN "Status" = 'Failed'
                    THEN 'This file could not be read. Delete this version and upload the file again to try once more.' END
                WHERE "Status" = 'Failed' OR "ParseErrorMessage" IS NOT NULL
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ParseJobs");

            migrationBuilder.DropIndex(
                name: "IX_IfcElements_ModelId_Tag",
                table: "IfcElements");

            migrationBuilder.DropColumn(
                name: "LongName",
                table: "IfcElements");

            migrationBuilder.DropColumn(
                name: "Tag",
                table: "IfcElements");
        }
    }
}
