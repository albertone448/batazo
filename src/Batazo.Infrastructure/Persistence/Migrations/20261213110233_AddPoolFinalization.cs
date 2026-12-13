using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Batazo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPoolFinalization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "finalized_at",
                table: "pools",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "pool_final_standings",
                columns: table => new
                {
                    pool_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    position = table.Column<int>(type: "integer", nullable: false),
                    username = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    points = table.Column<int>(type: "integer", nullable: false),
                    exact_count = table.Column<int>(type: "integer", nullable: false),
                    difference_count = table.Column<int>(type: "integer", nullable: false),
                    predicted_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pool_final_standings", x => new { x.pool_id, x.user_id });
                    table.ForeignKey(
                        name: "fk_pool_final_standings_pools_pool_id",
                        column: x => x.pool_id,
                        principalTable: "pools",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pool_final_standings_pool_id_position",
                table: "pool_final_standings",
                columns: new[] { "pool_id", "position" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pool_final_standings");

            migrationBuilder.DropColumn(
                name: "finalized_at",
                table: "pools");
        }
    }
}
