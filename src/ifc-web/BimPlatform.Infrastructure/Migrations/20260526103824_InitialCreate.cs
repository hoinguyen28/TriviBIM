using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BimPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Projects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    OwnerId = table.Column<string>(type: "character varying(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projects", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "IfcFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    StoragePath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    SizeInBytes = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ParseErrorMessage = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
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

            migrationBuilder.CreateTable(
                name: "IfcModels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IfcFileId = table.Column<Guid>(type: "uuid", nullable: false),
                    SchemaVersion = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ProjectName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    SiteName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    BuildingName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ElementCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IfcModels", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IfcModels_IfcFiles_IfcFileId",
                        column: x => x.IfcFileId,
                        principalTable: "IfcFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "IfcElements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ModelId = table.Column<Guid>(type: "uuid", nullable: false),
                    GlobalId = table.Column<string>(type: "character varying(22)", maxLength: 22, nullable: false),
                    Name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    ElementType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IfcType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    StoreyName = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    BBoxMinX = table.Column<double>(type: "double precision", nullable: true),
                    BBoxMinY = table.Column<double>(type: "double precision", nullable: true),
                    BBoxMinZ = table.Column<double>(type: "double precision", nullable: true),
                    BBoxMaxX = table.Column<double>(type: "double precision", nullable: true),
                    BBoxMaxY = table.Column<double>(type: "double precision", nullable: true),
                    BBoxMaxZ = table.Column<double>(type: "double precision", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IfcElements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IfcElements_IfcModels_ModelId",
                        column: x => x.ModelId,
                        principalTable: "IfcModels",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PropertySets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ElementId = table.Column<Guid>(type: "uuid", nullable: false),
                    SetName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    PropertyName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Value = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Unit = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DataType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PropertySets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PropertySets_IfcElements_ElementId",
                        column: x => x.ElementId,
                        principalTable: "IfcElements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IfcElements_ModelId",
                table: "IfcElements",
                column: "ModelId");

            migrationBuilder.CreateIndex(
                name: "IX_IfcElements_ModelId_GlobalId",
                table: "IfcElements",
                columns: new[] { "ModelId", "GlobalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IfcFiles_ProjectId",
                table: "IfcFiles",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_IfcModels_IfcFileId",
                table: "IfcModels",
                column: "IfcFileId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Projects_OwnerId",
                table: "Projects",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_PropertySets_ElementId",
                table: "PropertySets",
                column: "ElementId");

            migrationBuilder.CreateIndex(
                name: "IX_PropertySets_ElementId_SetName",
                table: "PropertySets",
                columns: new[] { "ElementId", "SetName" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PropertySets");

            migrationBuilder.DropTable(
                name: "IfcElements");

            migrationBuilder.DropTable(
                name: "IfcModels");

            migrationBuilder.DropTable(
                name: "IfcFiles");

            migrationBuilder.DropTable(
                name: "Projects");
        }
    }
}
