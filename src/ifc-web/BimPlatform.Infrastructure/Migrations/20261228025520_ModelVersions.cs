using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BimPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ModelVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_IfcModels_IfcFiles_IfcFileId",
                table: "IfcModels");

            migrationBuilder.RenameColumn(
                name: "IfcFileId",
                table: "IfcModels",
                newName: "VersionId");

            migrationBuilder.RenameIndex(
                name: "IX_IfcModels_IfcFileId",
                table: "IfcModels",
                newName: "IX_IfcModels_VersionId");

            migrationBuilder.CreateTable(
                name: "Models",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NormalizedName = table.Column<string>(type: "text", nullable: false, collation: "und-x-icu"),
                    LastVersionNumber = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Models", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Models_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UnusedFiles",
                columns: table => new
                {
                    StoragePath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    IsReserved = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnusedFiles", x => x.StoragePath);
                });

            migrationBuilder.CreateTable(
                name: "ModelVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ModelId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    FileName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    StoragePath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    SizeInBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    UploadedById = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ParseErrorMessage = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ModelVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ModelVersions_Models_ModelId",
                        column: x => x.ModelId,
                        principalTable: "Models",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ModelVersions_UserAccounts_UploadedById",
                        column: x => x.UploadedById,
                        principalTable: "UserAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Models_ProjectId_NormalizedName",
                table: "Models",
                columns: new[] { "ProjectId", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ModelVersions_ModelId_Number",
                table: "ModelVersions",
                columns: new[] { "ModelId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ModelVersions_UploadedById",
                table: "ModelVersions",
                column: "UploadedById");

            // Every old file becomes version 1 of its own model. Equal names in one project get a part of the id behind them.
            migrationBuilder.Sql("""
                INSERT INTO "Models" ("Id", "ProjectId", "Name", "NormalizedName", "LastVersionNumber", "CreatedAt")
                SELECT "Id", "ProjectId", "Name", upper(normalize("Name", NFC) COLLATE "und-x-icu"), 1, "CreatedAt"
                FROM (
                    SELECT "Id", "ProjectId", "CreatedAt", CASE
                        WHEN row_number() OVER (PARTITION BY "ProjectId", upper(normalize("Name", NFC) COLLATE "und-x-icu") ORDER BY "CreatedAt", "Id") = 1 THEN "Name"
                        ELSE "Name" || ' (' || "Id" || ')' END AS "Name"
                    FROM (
                        SELECT "Id", "ProjectId", "CreatedAt",
                            coalesce(nullif(btrim(left(regexp_replace("OriginalFileName", '\.ifc$', '', 'i'), 150)), ''), 'Model') AS "Name"
                        FROM "IfcFiles") named) numbered;

                INSERT INTO "ModelVersions" ("Id", "ModelId", "Number", "FileName", "StoragePath", "SizeInBytes", "Sha256", "Note", "Status", "ParseErrorMessage", "CreatedAt", "UpdatedAt")
                SELECT "Id", "Id", 1, "OriginalFileName", "StoragePath", "SizeInBytes", '', '', "Status", "ParseErrorMessage", "CreatedAt", "UpdatedAt"
                FROM "IfcFiles";
                """);

            migrationBuilder.DropTable(
                name: "IfcFiles");

            migrationBuilder.AddForeignKey(
                name: "FK_IfcModels_ModelVersions_VersionId",
                table: "IfcModels",
                column: "VersionId",
                principalTable: "ModelVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_IfcModels_ModelVersions_VersionId",
                table: "IfcModels");

            migrationBuilder.RenameColumn(
                name: "VersionId",
                table: "IfcModels",
                newName: "IfcFileId");

            migrationBuilder.RenameIndex(
                name: "IX_IfcModels_VersionId",
                table: "IfcModels",
                newName: "IX_IfcModels_IfcFileId");

            migrationBuilder.CreateTable(
                name: "IfcFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ParseErrorMessage = table.Column<string>(type: "text", nullable: true),
                    SizeInBytes = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    StoragePath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IfcFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IfcFiles_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IfcFiles_ProjectId",
                table: "IfcFiles",
                column: "ProjectId");

            migrationBuilder.Sql("""
                INSERT INTO "IfcFiles" ("Id", "ProjectId", "OriginalFileName", "StoragePath", "SizeInBytes", "Status", "ParseErrorMessage", "CreatedAt", "UpdatedAt")
                SELECT v."Id", m."ProjectId", v."FileName", v."StoragePath", v."SizeInBytes", v."Status", v."ParseErrorMessage", v."CreatedAt", v."UpdatedAt"
                FROM "ModelVersions" v JOIN "Models" m ON m."Id" = v."ModelId";
                """);

            migrationBuilder.DropTable(
                name: "ModelVersions");

            migrationBuilder.DropTable(
                name: "UnusedFiles");

            migrationBuilder.DropTable(
                name: "Models");

            migrationBuilder.AddForeignKey(
                name: "FK_IfcModels_IfcFiles_IfcFileId",
                table: "IfcModels",
                column: "IfcFileId",
                principalTable: "IfcFiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
