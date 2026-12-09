using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkoutTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SharedExerciseCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                table: "MuscleGroups",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "UserId",
                table: "Exercises",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "Exercises" AS exercise
                SET "UserId" = muscle_group."UserId"
                FROM "MuscleGroups" AS muscle_group
                WHERE muscle_group."Id" = exercise."MuscleGroupId";

                INSERT INTO "MuscleGroups" ("UserId", "Name", "Description", "IsActive", "ImageReference")
                VALUES (NULL, 'Peito', NULL, TRUE, NULL),
                       (NULL, 'Costas', NULL, TRUE, NULL),
                       (NULL, 'Pernas', NULL, TRUE, NULL),
                       (NULL, 'Ombros', NULL, TRUE, NULL);

                INSERT INTO "Exercises" ("UserId", "MuscleGroupId", "Name", "Description", "IsActive", "ImageReference")
                SELECT NULL, muscle_group."Id", catalog.name, catalog.description, TRUE,
                       '/assets/img/treino/' || catalog.image || '.png'
                FROM (VALUES
                    ('Peito', 'Supino reto', 'Deitado no banco, empurre a barra/halteres para cima até estender os braços.', 'peito_supino_reto'),
                    ('Peito', 'Supino inclinado', 'Banco inclinado a 30-45°, foco na parte superior do peitoral.', 'peito_supino_inclinado'),
                    ('Peito', 'Crucifixo', 'Deitado, abra os braços com halteres em arco até sentir alongar o peito.', 'peito_crucifixo'),
                    ('Peito', 'Crossover', 'Em pé na polia, cruze os cabos à frente do corpo para isolar o peitoral.', 'peito_crossover'),
                    ('Costas', 'Puxada frontal', 'Sentado na polia alta, puxe a barra até a altura do peito.', 'costa_puxada_frontal'),
                    ('Costas', 'Remada baixa', 'Sentado, puxe o cabo em direção ao abdômen mantendo as costas retas.', 'costa_remada_baixa'),
                    ('Costas', 'Remada curvada', 'Em pé, incline o tronco e puxe a barra em direção ao abdômen.', 'costa_remada_curvada'),
                    ('Costas', 'Barra fixa', 'Pendurado na barra, puxe o corpo para cima até o queixo passar a barra.', 'costa_remada_fixa'),
                    ('Pernas', 'Agachamento livre', 'Em pé com barra nos ombros, agache até as coxas ficarem paralelas ao chão.', 'perna_agachamento_livre'),
                    ('Pernas', 'Leg press', 'Sentado na máquina, empurre a plataforma com os pés até estender as pernas.', 'perna_leg_press'),
                    ('Pernas', 'Cadeira extensora', 'Sentado, estenda as pernas contra a resistência para isolar o quadríceps.', 'perna_cadeira_extensora'),
                    ('Pernas', 'Cadeira flexora', 'Sentado, flexione as pernas puxando o peso para trás (posterior de coxa).', 'perna_cadeira_flexora'),
                    ('Pernas', 'Stiff', 'Em pé, com barra, incline o tronco mantendo as pernas semi-estendidas.', 'perna_stiff'),
                    ('Pernas', 'Panturrilha em pé', 'Em pé na máquina, eleve os calcanhares o máximo possível.', 'perna_panturrilha_pe'),
                    ('Ombros', 'Desenvolvimento militar', 'Sentado ou em pé, empurre a barra/halteres acima da cabeça.', 'ombro_desenvolvimento_militar'),
                    ('Ombros', 'Elevação lateral', 'Em pé, eleve os halteres lateralmente até a altura dos ombros.', 'ombro_elevacao_lateral'),
                    ('Ombros', 'Elevação frontal', 'Em pé, eleve os halteres à frente até a altura dos ombros.', 'ombro_elevacao_frontal'),
                    ('Ombros', 'Elevação posterior', 'Inclinado, eleve os halteres para os lados focando o deltoide posterior.', 'ombro_elevacao_posterior')
                ) AS catalog(group_name, name, description, image)
                JOIN "MuscleGroups" AS muscle_group
                  ON muscle_group."UserId" IS NULL AND muscle_group."Name" = catalog.group_name;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Exercises_UserId",
                table: "Exercises",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Exercises_AspNetUsers_UserId",
                table: "Exercises",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM "MuscleGroups" WHERE "UserId" IS NULL)
                       OR EXISTS (SELECT 1 FROM "Exercises" WHERE "UserId" IS NULL) THEN
                        RAISE EXCEPTION 'Não é possível reverter enquanto existirem cadastros compartilhados.';
                    END IF;
                END $$;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_Exercises_AspNetUsers_UserId",
                table: "Exercises");

            migrationBuilder.DropIndex(
                name: "IX_Exercises_UserId",
                table: "Exercises");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Exercises");

            migrationBuilder.AlterColumn<Guid>(
                name: "UserId",
                table: "MuscleGroups",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
