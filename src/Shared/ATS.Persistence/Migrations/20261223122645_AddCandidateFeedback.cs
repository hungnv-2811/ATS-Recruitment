using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATS.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCandidateFeedback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "first_viewed_at",
                schema: "recruitment",
                table: "applications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "rejection_reason",
                schema: "recruitment",
                table: "applications",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "result_email_sent_at",
                schema: "recruitment",
                table: "applications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "requirement_checks",
                schema: "aiscreening",
                table: "ai_scores",
                type: "text",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "requirement_checks",
                schema: "aiscreening",
                table: "ai_score_cache",
                type: "text",
                nullable: false,
                defaultValue: "[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "first_viewed_at",
                schema: "recruitment",
                table: "applications");

            migrationBuilder.DropColumn(
                name: "rejection_reason",
                schema: "recruitment",
                table: "applications");

            migrationBuilder.DropColumn(
                name: "result_email_sent_at",
                schema: "recruitment",
                table: "applications");

            migrationBuilder.DropColumn(
                name: "requirement_checks",
                schema: "aiscreening",
                table: "ai_scores");

            migrationBuilder.DropColumn(
                name: "requirement_checks",
                schema: "aiscreening",
                table: "ai_score_cache");
        }
    }
}
