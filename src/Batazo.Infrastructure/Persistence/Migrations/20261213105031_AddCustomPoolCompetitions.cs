using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Batazo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomPoolCompetitions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "owner_competition_id",
                table: "teams",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_custom",
                table: "competitions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "ix_teams_owner_competition_id",
                table: "teams",
                column: "owner_competition_id");

            migrationBuilder.AddForeignKey(
                name: "fk_teams_competitions_owner_competition_id",
                table: "teams",
                column: "owner_competition_id",
                principalTable: "competitions",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_teams_competitions_owner_competition_id",
                table: "teams");

            migrationBuilder.DropIndex(
                name: "ix_teams_owner_competition_id",
                table: "teams");

            migrationBuilder.DropColumn(
                name: "owner_competition_id",
                table: "teams");

            migrationBuilder.DropColumn(
                name: "is_custom",
                table: "competitions");
        }
    }
}
