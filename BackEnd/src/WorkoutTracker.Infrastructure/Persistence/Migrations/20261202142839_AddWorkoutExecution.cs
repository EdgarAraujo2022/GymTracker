using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace WorkoutTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkoutExecution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CurrentCycleNumber",
                table: "WorkoutGroups",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "Workouts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkoutGroupId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Workouts", x => x.Id);
                    table.CheckConstraint("CK_Workouts_Order", "\"Order\" > 0");
                    table.ForeignKey(
                        name: "FK_Workouts_WorkoutGroups_WorkoutGroupId",
                        column: x => x.WorkoutGroupId,
                        principalTable: "WorkoutGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkoutExecutions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkoutId = table.Column<int>(type: "integer", nullable: false),
                    CycleNumber = table.Column<int>(type: "integer", nullable: false),
                    WorkoutNameSnapshot = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    WorkoutGroupNameSnapshot = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FinishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkoutExecutions", x => x.Id);
                    table.CheckConstraint("CK_WorkoutExecutions_StatusFinishedAt", "(\"Status\" = 0 AND \"FinishedAt\" IS NULL) OR (\"Status\" = 1 AND \"FinishedAt\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_WorkoutExecutions_Workouts_WorkoutId",
                        column: x => x.WorkoutId,
                        principalTable: "Workouts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkoutExercises",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkoutId = table.Column<int>(type: "integer", nullable: false),
                    ExerciseId = table.Column<int>(type: "integer", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    Sets = table.Column<int>(type: "integer", nullable: false),
                    Repetitions = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    RestSeconds = table.Column<int>(type: "integer", nullable: false),
                    Observation = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkoutExercises", x => x.Id);
                    table.CheckConstraint("CK_WorkoutExercises_Order", "\"Order\" > 0");
                    table.CheckConstraint("CK_WorkoutExercises_RestSeconds", "\"RestSeconds\" >= 0");
                    table.CheckConstraint("CK_WorkoutExercises_Sets", "\"Sets\" > 0");
                    table.ForeignKey(
                        name: "FK_WorkoutExercises_Exercises_ExerciseId",
                        column: x => x.ExerciseId,
                        principalTable: "Exercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkoutExercises_Workouts_WorkoutId",
                        column: x => x.WorkoutId,
                        principalTable: "Workouts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkoutExecutionExercises",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkoutExecutionId = table.Column<int>(type: "integer", nullable: false),
                    WorkoutExerciseId = table.Column<int>(type: "integer", nullable: false),
                    ExerciseId = table.Column<int>(type: "integer", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    PlannedSets = table.Column<int>(type: "integer", nullable: false),
                    PlannedRepetitions = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PlannedRestSeconds = table.Column<int>(type: "integer", nullable: false),
                    PlannedObservation = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ExerciseNameSnapshot = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ExerciseDescriptionSnapshot = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ImageReferenceSnapshot = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkoutExecutionExercises", x => x.Id);
                    table.CheckConstraint("CK_WorkoutExecutionExercises_Order", "\"Order\" > 0");
                    table.CheckConstraint("CK_WorkoutExecutionExercises_PlannedRestSeconds", "\"PlannedRestSeconds\" >= 0");
                    table.CheckConstraint("CK_WorkoutExecutionExercises_PlannedSets", "\"PlannedSets\" > 0");
                    table.ForeignKey(
                        name: "FK_WorkoutExecutionExercises_Exercises_ExerciseId",
                        column: x => x.ExerciseId,
                        principalTable: "Exercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkoutExecutionExercises_WorkoutExecutions_WorkoutExecutio~",
                        column: x => x.WorkoutExecutionId,
                        principalTable: "WorkoutExecutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkoutExecutionSets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WorkoutExecutionExerciseId = table.Column<int>(type: "integer", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Load = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Repetitions = table.Column<int>(type: "integer", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Observation = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkoutExecutionSets", x => x.Id);
                    table.CheckConstraint("CK_WorkoutExecutionSets_Load", "\"Load\" >= 0");
                    table.CheckConstraint("CK_WorkoutExecutionSets_Number", "\"Number\" > 0");
                    table.CheckConstraint("CK_WorkoutExecutionSets_Repetitions", "\"Repetitions\" > 0");
                    table.ForeignKey(
                        name: "FK_WorkoutExecutionSets_WorkoutExecutionExercises_WorkoutExecu~",
                        column: x => x.WorkoutExecutionExerciseId,
                        principalTable: "WorkoutExecutionExercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_WorkoutGroups_CurrentCycleNumber",
                table: "WorkoutGroups",
                sql: "\"CurrentCycleNumber\" > 0");

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutExecutionExercises_ExerciseId",
                table: "WorkoutExecutionExercises",
                column: "ExerciseId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutExecutionExercises_WorkoutExecutionId_Order",
                table: "WorkoutExecutionExercises",
                columns: new[] { "WorkoutExecutionId", "Order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutExecutions_WorkoutId_CycleNumber_Status",
                table: "WorkoutExecutions",
                columns: new[] { "WorkoutId", "CycleNumber", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutExecutions_WorkoutId_InProgress",
                table: "WorkoutExecutions",
                column: "WorkoutId",
                unique: true,
                filter: "\"Status\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutExecutions_WorkoutId_Status_FinishedAt",
                table: "WorkoutExecutions",
                columns: new[] { "WorkoutId", "Status", "FinishedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutExecutionSets_WorkoutExecutionExerciseId_Number",
                table: "WorkoutExecutionSets",
                columns: new[] { "WorkoutExecutionExerciseId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutExercises_ExerciseId",
                table: "WorkoutExercises",
                column: "ExerciseId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutExercises_WorkoutId_ExerciseId",
                table: "WorkoutExercises",
                columns: new[] { "WorkoutId", "ExerciseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkoutExercises_WorkoutId_Order",
                table: "WorkoutExercises",
                columns: new[] { "WorkoutId", "Order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Workouts_WorkoutGroupId_IsActive_Order",
                table: "Workouts",
                columns: new[] { "WorkoutGroupId", "IsActive", "Order" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkoutExecutionSets");

            migrationBuilder.DropTable(
                name: "WorkoutExercises");

            migrationBuilder.DropTable(
                name: "WorkoutExecutionExercises");

            migrationBuilder.DropTable(
                name: "WorkoutExecutions");

            migrationBuilder.DropTable(
                name: "Workouts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_WorkoutGroups_CurrentCycleNumber",
                table: "WorkoutGroups");

            migrationBuilder.DropColumn(
                name: "CurrentCycleNumber",
                table: "WorkoutGroups");
        }
    }
}
