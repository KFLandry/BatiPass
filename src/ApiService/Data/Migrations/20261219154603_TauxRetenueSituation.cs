using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BatiPass.ApiService.Data.Migrations
{
    /// <inheritdoc />
    public partial class TauxRetenueSituation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TauxRetenue",
                table: "FacturesSituations",
                type: "numeric",
                nullable: true
            );

            migrationBuilder.Sql(
                """
                UPDATE "FacturesSituations"
                SET "TauxRetenue" = 5
                WHERE "MontantRetenue" IS NOT NULL
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "TauxRetenue", table: "FacturesSituations");
        }
    }
}
