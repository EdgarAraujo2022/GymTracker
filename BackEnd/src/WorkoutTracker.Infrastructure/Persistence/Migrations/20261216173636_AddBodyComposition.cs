using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkoutTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBodyComposition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BasalMetabolicRateKcal",
                table: "BodyMeasurements",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "BodyFatKg",
                table: "BodyMeasurements",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "BodyFatPercent",
                table: "BodyMeasurements",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "BodyWaterL",
                table: "BodyMeasurements",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ExamScore",
                table: "BodyMeasurements",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExamType",
                table: "BodyMeasurements",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LeanLeftArmKg",
                table: "BodyMeasurements",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LeanLeftLegKg",
                table: "BodyMeasurements",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LeanRightArmKg",
                table: "BodyMeasurements",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LeanRightLegKg",
                table: "BodyMeasurements",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LeanTrunkKg",
                table: "BodyMeasurements",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SkeletalMuscleKg",
                table: "BodyMeasurements",
                type: "numeric(5,2)",
                precision: 5,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "VisceralFatLevel",
                table: "BodyMeasurements",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_BodyMeasurements_ExamWeight",
                table: "BodyMeasurements",
                sql: "\"ExamType\" IS NULL OR \"WeightKg\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DO $$ BEGIN RAISE EXCEPTION 'Não é possível reverter a composição corporal sem perder os exames dos usuários.'; END $$;");
        }
    }
}
