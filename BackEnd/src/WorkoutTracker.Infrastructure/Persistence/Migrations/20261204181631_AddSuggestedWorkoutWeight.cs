using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkoutTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSuggestedWorkoutWeight : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "SuggestedWeight",
                table: "WorkoutExercises",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PlannedWeight",
                table: "WorkoutExecutionExercises",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_WorkoutExercises_SuggestedWeight",
                table: "WorkoutExercises",
                sql: "\"SuggestedWeight\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_WorkoutExecutionExercises_PlannedWeight",
                table: "WorkoutExecutionExercises",
                sql: "\"PlannedWeight\" >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_WorkoutExercises_SuggestedWeight",
                table: "WorkoutExercises");

            migrationBuilder.DropCheckConstraint(
                name: "CK_WorkoutExecutionExercises_PlannedWeight",
                table: "WorkoutExecutionExercises");

            migrationBuilder.DropColumn(
                name: "SuggestedWeight",
                table: "WorkoutExercises");

            migrationBuilder.DropColumn(
                name: "PlannedWeight",
                table: "WorkoutExecutionExercises");
        }
    }
}
