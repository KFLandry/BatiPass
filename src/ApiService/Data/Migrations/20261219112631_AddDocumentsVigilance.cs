using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BatiPass.ApiService.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentsVigilance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DocumentsVigilance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntrepriseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(
                        type: "character varying(40)",
                        maxLength: 40,
                        nullable: false
                    ),
                    Reference = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    DateEmission = table.Column<DateOnly>(type: "date", nullable: false),
                    DateExpiration = table.Column<DateOnly>(type: "date", nullable: false),
                    CleStockage = table.Column<string>(
                        type: "character varying(64)",
                        maxLength: 64,
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentsVigilance", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DocumentsVigilance_Entreprises_EntrepriseId",
                        column: x => x.EntrepriseId,
                        principalTable: "Entreprises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_DocumentsVigilance_CleStockage",
                table: "DocumentsVigilance",
                column: "CleStockage",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_DocumentsVigilance_EntrepriseId",
                table: "DocumentsVigilance",
                column: "EntrepriseId"
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "DocumentsVigilance");
        }
    }
}
