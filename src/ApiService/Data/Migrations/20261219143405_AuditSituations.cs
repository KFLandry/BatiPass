using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BatiPass.ApiService.Data.Migrations
{
    /// <inheritdoc />
    public partial class AuditSituations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FacturesSituations",
                columns: table => new
                {
                    Id = table
                        .Column<long>(type: "bigint", nullable: false)
                        .Annotation(
                            "Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                        ),
                    ChantierId = table.Column<Guid>(type: "uuid", nullable: false),
                    DateAuditUtc = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false
                    ),
                    Numero = table.Column<string>(type: "text", nullable: true),
                    DateFacture = table.Column<DateOnly>(type: "date", nullable: false),
                    Avancement = table.Column<decimal>(type: "numeric", nullable: false),
                    MontantHt = table.Column<decimal>(type: "numeric", nullable: false),
                    TauxTva = table.Column<decimal>(type: "numeric", nullable: true),
                    MentionAutoliquidation = table.Column<bool>(type: "boolean", nullable: false),
                    MontantRetenue = table.Column<decimal>(type: "numeric", nullable: true),
                    Conforme = table.Column<bool>(type: "boolean", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FacturesSituations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacturesSituations_Chantiers_ChantierId",
                        column: x => x.ChantierId,
                        principalTable: "Chantiers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateTable(
                name: "AnomaliesAudit",
                columns: table => new
                {
                    Id = table
                        .Column<long>(type: "bigint", nullable: false)
                        .Annotation(
                            "Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn
                        ),
                    FactureSituationId = table.Column<long>(type: "bigint", nullable: false),
                    Titre = table.Column<string>(type: "text", nullable: false),
                    Severite = table.Column<string>(type: "text", nullable: false),
                    Explication = table.Column<string>(type: "text", nullable: false),
                    Correction = table.Column<string>(type: "text", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnomaliesAudit", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AnomaliesAudit_FacturesSituations_FactureSituationId",
                        column: x => x.FactureSituationId,
                        principalTable: "FacturesSituations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade
                    );
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_AnomaliesAudit_FactureSituationId",
                table: "AnomaliesAudit",
                column: "FactureSituationId"
            );

            migrationBuilder.CreateIndex(
                name: "IX_FacturesSituations_ChantierId_Id",
                table: "FacturesSituations",
                columns: new[] { "ChantierId", "Id" }
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "AnomaliesAudit");

            migrationBuilder.DropTable(name: "FacturesSituations");
        }
    }
}
