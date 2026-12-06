using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Batazo.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPoolsAndMemberships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pools",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    competition_id = table.Column<Guid>(type: "uuid", nullable: false),
                    admin_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    invite_code = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    exact_points = table.Column<int>(type: "integer", nullable: false),
                    difference_points = table.Column<int>(type: "integer", nullable: false),
                    outcome_points = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pools", x => x.id);
                    table.CheckConstraint("ck_pools_scoring_rules", "outcome_points >= 0 AND difference_points >= outcome_points AND exact_points >= difference_points");
                    table.ForeignKey(
                        name: "fk_pools_asp_net_users_admin_user_id",
                        column: x => x.admin_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pools_competitions_competition_id",
                        column: x => x.competition_id,
                        principalTable: "competitions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pool_members",
                columns: table => new
                {
                    pool_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    joined_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pool_members", x => new { x.pool_id, x.user_id });
                    table.ForeignKey(
                        name: "fk_pool_members_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_pool_members_pools_pool_id",
                        column: x => x.pool_id,
                        principalTable: "pools",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pool_membership_audits",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    pool_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    performed_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pool_membership_audits", x => x.id);
                    table.ForeignKey(
                        name: "fk_pool_membership_audits_asp_net_users_performed_by_user_id",
                        column: x => x.performed_by_user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pool_membership_audits_asp_net_users_user_id",
                        column: x => x.user_id,
                        principalTable: "asp_net_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_pool_membership_audits_pools_pool_id",
                        column: x => x.pool_id,
                        principalTable: "pools",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pool_members_user_id",
                table: "pool_members",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_pool_membership_audits_performed_by_user_id",
                table: "pool_membership_audits",
                column: "performed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_pool_membership_audits_pool_id_occurred_at",
                table: "pool_membership_audits",
                columns: new[] { "pool_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_pool_membership_audits_user_id",
                table: "pool_membership_audits",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_pools_admin_user_id",
                table: "pools",
                column: "admin_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_pools_competition_id",
                table: "pools",
                column: "competition_id");

            migrationBuilder.CreateIndex(
                name: "ix_pools_invite_code",
                table: "pools",
                column: "invite_code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pool_members");

            migrationBuilder.DropTable(
                name: "pool_membership_audits");

            migrationBuilder.DropTable(
                name: "pools");
        }
    }
}
