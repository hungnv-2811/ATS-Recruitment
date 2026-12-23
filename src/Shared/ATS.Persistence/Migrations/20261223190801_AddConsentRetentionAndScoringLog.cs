using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATS.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddConsentRetentionAndScoringLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "consent_version",
                schema: "recruitment",
                table: "cvs",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "consented_at",
                schema: "recruitment",
                table: "cvs",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "anonymized_at",
                schema: "recruitment",
                table: "applications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "keep_consent_at",
                schema: "recruitment",
                table: "applications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "keep_consent_version",
                schema: "recruitment",
                table: "applications",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "keep_consent_withdrawn_at",
                schema: "recruitment",
                table: "applications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "rejected_at",
                schema: "recruitment",
                table: "applications",
                type: "timestamp with time zone",
                nullable: true);

            // Don da Tu choi tu truoc lay moc tu updated_at (Rejected la trang thai cuoi nen cot do chinh la luc
            // tu choi). CO Y khong dien gi cho cac cot dong y: du lieu cu CHUA dong y (FR-23).
            migrationBuilder.Sql(
                "UPDATE recruitment.applications SET rejected_at = updated_at WHERE status = 'Rejected';");

            migrationBuilder.CreateTable(
                name: "scoring_logs",
                schema: "aiscreening",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cv_id = table.Column<Guid>(type: "uuid", nullable: true),
                    application_id = table.Column<Guid>(type: "uuid", nullable: true),
                    screening_job_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cv_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    cache_hit = table.Column<bool>(type: "boolean", nullable: false),
                    adapter_used = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    model_version = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    prompt_version = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    score = table.Column<int>(type: "integer", nullable: false),
                    previous_score = table.Column<int>(type: "integer", nullable: true),
                    previous_adapter_used = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    anonymized_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_scoring_logs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_scoring_logs_application_id",
                schema: "aiscreening",
                table: "scoring_logs",
                column: "application_id");

            migrationBuilder.CreateIndex(
                name: "ix_scoring_logs_cv_id",
                schema: "aiscreening",
                table: "scoring_logs",
                column: "cv_id");

            migrationBuilder.CreateIndex(
                name: "ix_scoring_logs_job_id_created_at",
                schema: "aiscreening",
                table: "scoring_logs",
                columns: new[] { "job_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_scoring_logs_user_id",
                schema: "aiscreening",
                table: "scoring_logs",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "scoring_logs",
                schema: "aiscreening");

            migrationBuilder.DropColumn(
                name: "consent_version",
                schema: "recruitment",
                table: "cvs");

            migrationBuilder.DropColumn(
                name: "consented_at",
                schema: "recruitment",
                table: "cvs");

            migrationBuilder.DropColumn(
                name: "anonymized_at",
                schema: "recruitment",
                table: "applications");

            migrationBuilder.DropColumn(
                name: "keep_consent_at",
                schema: "recruitment",
                table: "applications");

            migrationBuilder.DropColumn(
                name: "keep_consent_version",
                schema: "recruitment",
                table: "applications");

            migrationBuilder.DropColumn(
                name: "keep_consent_withdrawn_at",
                schema: "recruitment",
                table: "applications");

            migrationBuilder.DropColumn(
                name: "rejected_at",
                schema: "recruitment",
                table: "applications");
        }
    }
}
