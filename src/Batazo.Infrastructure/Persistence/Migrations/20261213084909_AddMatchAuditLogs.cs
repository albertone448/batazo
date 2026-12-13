using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Batazo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchAuditLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "match_audit_logs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    match_id = table.Column<Guid>(type: "uuid", nullable: false),
                    previous_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    new_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    previous_home_score = table.Column<int>(type: "integer", nullable: true),
                    previous_away_score = table.Column<int>(type: "integer", nullable: true),
                    new_home_score = table.Column<int>(type: "integer", nullable: true),
                    new_away_score = table.Column<int>(type: "integer", nullable: true),
                    previous_kickoff_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    new_kickoff_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    source = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    performed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_match_audit_logs", x => x.id);
                    table.ForeignKey(
                        name: "fk_match_audit_logs_asp_net_users_performed_by_user_id",
                        column: x => x.performed_by_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_match_audit_logs_matches_match_id",
                        column: x => x.match_id,
                        principalTable: "matches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_match_audit_logs_match_id_occurred_at",
                table: "match_audit_logs",
                columns: new[] { "match_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_match_audit_logs_performed_by_user_id",
                table: "match_audit_logs",
                column: "performed_by_user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "match_audit_logs");
        }
    }
}
