using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ATS.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddScoringLogAndRetention : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_ai_scores_application_id",
                schema: "aiscreening",
                table: "ai_scores");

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

            // Don da Tu choi TRUOC khi co cot nay: moc gan dung nhat la lan sua cuoi (Tu choi la trang thai
            // cuoi, sau do UpdatedAt khong doi nua). Thieu buoc nay thi UC-13 khong bao gio xu ly don cu.
            migrationBuilder.Sql("UPDATE recruitment.applications SET rejected_at = updated_at WHERE status = 'Rejected';");

            migrationBuilder.AddColumn<string>(
                name: "input_hash",
                schema: "aiscreening",
                table: "ai_scores",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "scoring_logs",
                schema: "aiscreening",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cv_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cv_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    application_id = table.Column<Guid>(type: "uuid", nullable: true),
                    screening_job_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cache_hit = table.Column<bool>(type: "boolean", nullable: false),
                    adapter_used = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    model_version = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    prompt_version = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    score = table.Column<int>(type: "integer", nullable: false),
                    applied_to_application = table.Column<bool>(type: "boolean", nullable: false),
                    previous_score = table.Column<int>(type: "integer", nullable: true),
                    previous_adapter_used = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    anonymized_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_scoring_logs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "screening_job_items",
                schema: "aiscreening",
                columns: table => new
                {
                    screening_job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    application_id = table.Column<Guid>(type: "uuid", nullable: false),
                    succeeded = table.Column<bool>(type: "boolean", nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_screening_job_items", x => new { x.screening_job_id, x.application_id });
                    table.ForeignKey(
                        name: "fk_screening_job_items_screening_jobs_screening_job_id",
                        column: x => x.screening_job_id,
                        principalSchema: "aiscreening",
                        principalTable: "screening_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_applications_rejected_at",
                schema: "recruitment",
                table: "applications",
                column: "rejected_at",
                filter: "rejected_at IS NOT NULL AND anonymized_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_ai_scores_application_id",
                schema: "aiscreening",
                table: "ai_scores",
                column: "application_id",
                unique: true)
                .Annotation("Npgsql:IndexInclude", new[] { "score", "screening_status", "adapter_used" });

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

            migrationBuilder.DropTable(
                name: "screening_job_items",
                schema: "aiscreening");

            migrationBuilder.DropIndex(
                name: "ix_applications_rejected_at",
                schema: "recruitment",
                table: "applications");

            migrationBuilder.DropIndex(
                name: "ix_ai_scores_application_id",
                schema: "aiscreening",
                table: "ai_scores");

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
                name: "keep_consent_withdrawn_at",
                schema: "recruitment",
                table: "applications");

            migrationBuilder.DropColumn(
                name: "rejected_at",
                schema: "recruitment",
                table: "applications");

            migrationBuilder.DropColumn(
                name: "input_hash",
                schema: "aiscreening",
                table: "ai_scores");

            migrationBuilder.CreateIndex(
                name: "ix_ai_scores_application_id",
                schema: "aiscreening",
                table: "ai_scores",
                column: "application_id",
                unique: true)
                .Annotation("Npgsql:IndexInclude", new[] { "score", "screening_status" });
        }
    }
}
