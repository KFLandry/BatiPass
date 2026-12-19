using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BatiPass.ApiService.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialEntreprise : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Entreprises",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProprietaireSub = table.Column<string>(
                        type: "character varying(255)",
                        maxLength: 255,
                        nullable: false
                    ),
                    RaisonSociale = table.Column<string>(
                        type: "character varying(200)",
                        maxLength: 200,
                        nullable: false
                    ),
                    Siret = table.Column<string>(
                        type: "character varying(14)",
                        maxLength: 14,
                        nullable: false
                    ),
                    Metier = table.Column<string>(
                        type: "character varying(100)",
                        maxLength: 100,
                        nullable: false
                    ),
                    EmailContact = table.Column<string>(
                        type: "character varying(320)",
                        maxLength: 320,
                        nullable: false
                    ),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entreprises", x => x.Id);
                }
            );

            migrationBuilder.InsertData(
                table: "Entreprises",
                columns: new[]
                {
                    "Id",
                    "EmailContact",
                    "Metier",
                    "ProprietaireSub",
                    "RaisonSociale",
                    "Siret",
                },
                values: new object[]
                {
                    new Guid("f64ce8c9-85f4-4c06-b054-6bdd29958407"),
                    "camille@batipass.example",
                    "Maçonnerie",
                    "4265952c-2aa7-4974-a6a1-f3b2db6cf0e8",
                    "Camille Bâtiment (démonstration)",
                    "12345678901237",
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_Entreprises_ProprietaireSub",
                table: "Entreprises",
                column: "ProprietaireSub",
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_Entreprises_Siret",
                table: "Entreprises",
                column: "Siret",
                unique: true
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "Entreprises");
        }
    }
}
