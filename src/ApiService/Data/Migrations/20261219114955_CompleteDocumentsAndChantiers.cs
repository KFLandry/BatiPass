using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BatiPass.ApiService.Data.Migrations
{
    /// <inheritdoc />
    public partial class CompleteDocumentsAndChantiers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DocumentsVigilance_EntrepriseId",
                table: "DocumentsVigilance"
            );

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DateDecisionUtc",
                table: "DocumentsVigilance",
                type: "timestamp with time zone",
                nullable: true
            );

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DateDepotUtc",
                table: "DocumentsVigilance",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP"
            );

            migrationBuilder.AddColumn<string>(
                name: "MotifRefus",
                table: "DocumentsVigilance",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true
            );

            migrationBuilder.AddColumn<Guid>(
                name: "RemplaceDocumentId",
                table: "DocumentsVigilance",
                type: "uuid",
                nullable: true
            );

            migrationBuilder.AddColumn<string>(
                name: "StatutValidation",
                table: "DocumentsVigilance",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "EnAttente"
            );

            migrationBuilder.CreateTable(
                name: "Chantiers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EntrepriseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nom = table.Column<string>(
                        type: "character varying(160)",
                        maxLength: 160,
                        nullable: false
                    ),
                    ClientNom = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: false
                    ),
                    ClientSiret = table.Column<string>(
                        type: "character varying(14)",
                        maxLength: 14,
                        nullable: false
                    ),
                    TypeMarche = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false
                    ),
                    MontantHt = table.Column<decimal>(type: "numeric", nullable: false),
                    RetenueActive = table.Column<bool>(type: "boolean", nullable: false),
                    TauxRetenue = table.Column<decimal>(type: "numeric", nullable: false),
                    CodeServiceChorus = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                    NumeroEngagement = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: true
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chantiers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Chantiers_Entreprises_EntrepriseId",
                        column: x => x.EntrepriseId,
                        principalTable: "Entreprises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_DocumentsVigilance_EntrepriseId_DateDepotUtc",
                table: "DocumentsVigilance",
                columns: new[] { "EntrepriseId", "DateDepotUtc" }
            );

            migrationBuilder.CreateIndex(
                name: "IX_DocumentsVigilance_RemplaceDocumentId",
                table: "DocumentsVigilance",
                column: "RemplaceDocumentId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_Chantiers_EntrepriseId",
                table: "Chantiers",
                column: "EntrepriseId"
            );

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentsVigilance_DocumentsVigilance_RemplaceDocumentId",
                table: "DocumentsVigilance",
                column: "RemplaceDocumentId",
                principalTable: "DocumentsVigilance",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DocumentsVigilance_DocumentsVigilance_RemplaceDocumentId",
                table: "DocumentsVigilance"
            );

            migrationBuilder.DropTable(name: "Chantiers");

            migrationBuilder.DropIndex(
                name: "IX_DocumentsVigilance_EntrepriseId_DateDepotUtc",
                table: "DocumentsVigilance"
            );

            migrationBuilder.DropIndex(
                name: "IX_DocumentsVigilance_RemplaceDocumentId",
                table: "DocumentsVigilance"
            );

            migrationBuilder.DropColumn(name: "DateDecisionUtc", table: "DocumentsVigilance");

            migrationBuilder.DropColumn(name: "DateDepotUtc", table: "DocumentsVigilance");

            migrationBuilder.DropColumn(name: "MotifRefus", table: "DocumentsVigilance");

            migrationBuilder.DropColumn(name: "RemplaceDocumentId", table: "DocumentsVigilance");

            migrationBuilder.DropColumn(name: "StatutValidation", table: "DocumentsVigilance");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentsVigilance_EntrepriseId",
                table: "DocumentsVigilance",
                column: "EntrepriseId"
            );
        }
    }
}
