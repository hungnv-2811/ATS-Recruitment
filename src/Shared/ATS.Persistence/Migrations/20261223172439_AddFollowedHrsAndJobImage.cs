using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATS.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFollowedHrsAndJobImage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "image_path",
                schema: "recruitment",
                table: "jobs",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "followed_hrs",
                schema: "recruitment",
                columns: table => new
                {
                    candidate_id = table.Column<Guid>(type: "uuid", nullable: false),
                    hr_profile_id = table.Column<Guid>(type: "uuid", nullable: false),
                    followed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_followed_hrs", x => new { x.candidate_id, x.hr_profile_id });
                    table.ForeignKey(
                        name: "fk_followed_hrs_candidates_candidate_id",
                        column: x => x.candidate_id,
                        principalSchema: "recruitment",
                        principalTable: "candidates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_followed_hrs_hr_profile_hr_profile_id",
                        column: x => x.hr_profile_id,
                        principalSchema: "recruitment",
                        principalTable: "hr_profiles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_followed_hrs_hr_profile_id",
                schema: "recruitment",
                table: "followed_hrs",
                column: "hr_profile_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "followed_hrs",
                schema: "recruitment");

            migrationBuilder.DropColumn(
                name: "image_path",
                schema: "recruitment",
                table: "jobs");
        }
    }
}
