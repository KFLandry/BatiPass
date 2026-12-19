using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BatiPass.ApiService.Data.Migrations
{
    /// <inheritdoc />
    public partial class ContexteContractuelAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AssuranceDecennaleRequise",
                table: "FacturesSituations",
                type: "boolean",
                nullable: true
            );

            migrationBuilder.AddColumn<bool>(
                name: "AutoliquidationRequise",
                table: "FacturesSituations",
                type: "boolean",
                nullable: true
            );

            migrationBuilder.AddColumn<DateOnly>(
                name: "DateControleVigilance",
                table: "FacturesSituations",
                type: "date",
                nullable: true
            );

            migrationBuilder.AddColumn<DateOnly>(
                name: "DateFinPrevue",
                table: "FacturesSituations",
                type: "date",
                nullable: true
            );

            migrationBuilder.AddColumn<DateOnly>(
                name: "DateOuvertureTravaux",
                table: "FacturesSituations",
                type: "date",
                nullable: true
            );

            migrationBuilder.AddColumn<DateOnly>(
                name: "DateSignatureContrat",
                table: "FacturesSituations",
                type: "date",
                nullable: true
            );

            migrationBuilder.AddColumn<decimal>(
                name: "MontantContratHt",
                table: "FacturesSituations",
                type: "numeric",
                nullable: true
            );

            migrationBuilder.AddColumn<bool>(
                name: "RetenueParCaution",
                table: "FacturesSituations",
                type: "boolean",
                nullable: true
            );

            migrationBuilder.AddColumn<bool>(
                name: "AssuranceDecennaleRequise",
                table: "Chantiers",
                type: "boolean",
                nullable: true
            );

            migrationBuilder.AddColumn<bool>(
                name: "AutoliquidationRequise",
                table: "Chantiers",
                type: "boolean",
                nullable: true
            );

            migrationBuilder.AddColumn<DateOnly>(
                name: "DateFinPrevue",
                table: "Chantiers",
                type: "date",
                nullable: true
            );

            migrationBuilder.AddColumn<DateOnly>(
                name: "DateOuvertureTravaux",
                table: "Chantiers",
                type: "date",
                nullable: true
            );

            migrationBuilder.AddColumn<DateOnly>(
                name: "DateSignatureContrat",
                table: "Chantiers",
                type: "date",
                nullable: true
            );

            migrationBuilder.AddColumn<bool>(
                name: "RetenueParCaution",
                table: "Chantiers",
                type: "boolean",
                nullable: false,
                defaultValue: false
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AssuranceDecennaleRequise",
                table: "FacturesSituations"
            );

            migrationBuilder.DropColumn(
                name: "AutoliquidationRequise",
                table: "FacturesSituations"
            );

            migrationBuilder.DropColumn(name: "DateControleVigilance", table: "FacturesSituations");

            migrationBuilder.DropColumn(name: "DateFinPrevue", table: "FacturesSituations");

            migrationBuilder.DropColumn(name: "DateOuvertureTravaux", table: "FacturesSituations");

            migrationBuilder.DropColumn(name: "DateSignatureContrat", table: "FacturesSituations");

            migrationBuilder.DropColumn(name: "MontantContratHt", table: "FacturesSituations");

            migrationBuilder.DropColumn(name: "RetenueParCaution", table: "FacturesSituations");

            migrationBuilder.DropColumn(name: "AssuranceDecennaleRequise", table: "Chantiers");

            migrationBuilder.DropColumn(name: "AutoliquidationRequise", table: "Chantiers");

            migrationBuilder.DropColumn(name: "DateFinPrevue", table: "Chantiers");

            migrationBuilder.DropColumn(name: "DateOuvertureTravaux", table: "Chantiers");

            migrationBuilder.DropColumn(name: "DateSignatureContrat", table: "Chantiers");

            migrationBuilder.DropColumn(name: "RetenueParCaution", table: "Chantiers");
        }
    }
}
