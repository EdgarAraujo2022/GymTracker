using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace WorkoutTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCardioExecutions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF (SELECT COUNT(*) FROM "MuscleGroups" WHERE "UserId" IS NULL AND "Name" = 'Cardio') <> 1
                       OR EXISTS (SELECT 1 FROM "MuscleGroups" WHERE "UserId" IS NULL AND "Name" = 'Cardio' AND NOT "IsActive") THEN
                        RAISE EXCEPTION 'O grupo padrão Cardio deve existir uma única vez e estar ativo.';
                    END IF;
                END $$;
                INSERT INTO "Exercises" ("UserId", "MuscleGroupId", "Name", "Description", "IsActive", "ImageReference")
                SELECT NULL, g."Id", catalog.name, NULL, TRUE, catalog.image
                FROM (VALUES
                    ('Esteira', '/assets/img/treino/cardio_esteira.png'),
                    ('Bicicleta', '/assets/img/treino/cardio_bicicleta.png'),
                    ('Elíptico', '/assets/img/treino/cardio_eliptico.png'),
                    ('Escada', '/assets/img/treino/cardio_escada.png')
                ) AS catalog(name, image)
                JOIN "MuscleGroups" AS g ON g."UserId" IS NULL AND g."Name" = 'Cardio'
                WHERE NOT EXISTS (
                    SELECT 1 FROM "Exercises" AS e
                    WHERE e."UserId" IS NULL AND e."MuscleGroupId" = g."Id"
                      AND lower(e."Name") = lower(catalog.name)
                );
                """);
            migrationBuilder.CreateTable(
                name: "CardioExecutions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExerciseId = table.Column<int>(type: "integer", nullable: false),
                    ExerciseName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ImageReference = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RunningSince = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FinishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ElapsedTicks = table.Column<long>(type: "bigint", nullable: false),
                    DistanceKm = table.Column<decimal>(type: "numeric(10,3)", precision: 10, scale: 3, nullable: true),
                    Observation = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CardioExecutions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CardioExecutions_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CardioExecutions_Exercises_ExerciseId",
                        column: x => x.ExerciseId,
                        principalTable: "Exercises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CardioExecutions_ExerciseId",
                table: "CardioExecutions",
                column: "ExerciseId");

            migrationBuilder.CreateIndex(
                name: "IX_CardioExecutions_UserId",
                table: "CardioExecutions",
                column: "UserId",
                unique: true,
                filter: "\"FinishedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CardioExecutions_UserId_FinishedAt",
                table: "CardioExecutions",
                columns: new[] { "UserId", "FinishedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DO $$ BEGIN RAISE EXCEPTION 'Não é possível reverter cardio sem preservar os registros e relacionamentos.'; END $$;");
        }
    }
}
