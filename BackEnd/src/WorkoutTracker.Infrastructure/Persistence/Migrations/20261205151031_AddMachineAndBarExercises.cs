using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkoutTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMachineAndBarExercises : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (
                        SELECT expected.name FROM (VALUES ('Peito'), ('Costas'), ('Bíceps')) AS expected(name)
                        LEFT JOIN "MuscleGroups" AS muscle_group
                          ON muscle_group."UserId" IS NULL AND muscle_group."Name" = expected.name
                        GROUP BY expected.name HAVING COUNT(muscle_group."Id") <> 1 OR NOT BOOL_AND(muscle_group."IsActive")
                    ) THEN
                        RAISE EXCEPTION 'Os grupos padrão Peito, Costas e Bíceps devem existir uma única vez e estar ativos.';
                    END IF;
                    IF EXISTS (
                        SELECT 1 FROM "Exercises" AS exercise
                        JOIN "MuscleGroups" AS muscle_group ON muscle_group."Id" = exercise."MuscleGroupId"
                        JOIN (VALUES
                            ('Peito', 'Supino reto máquina', 'peito_supino_reto_maquina.png'),
                            ('Peito', 'Supino inclinado máquina', 'peito_supino_inclinado_maquina.png'),
                            ('Costas', 'Remada máquina', 'costa_remada_maquina.png'),
                            ('Costas', 'Puxada frontal pegada aberta', 'costa_puxa_frontal_aberta.png'),
                            ('Bíceps', 'Rosca barra W', 'biceps_rosca_w.png')
                        ) AS catalog(group_name, name, image)
                          ON muscle_group."Name" = catalog.group_name AND exercise."Name" = catalog.name
                        WHERE exercise."UserId" IS NULL AND muscle_group."UserId" IS NULL
                        GROUP BY catalog.group_name, catalog.name, catalog.image
                        HAVING COUNT(*) > 1 OR BOOL_OR(NOT exercise."IsActive" OR exercise."ImageReference" IS DISTINCT FROM '/assets/img/treino/' || catalog.image)
                    ) THEN
                        RAISE EXCEPTION 'Os exercícios padrão existentes divergem do catálogo ou estão duplicados.';
                    END IF;
                END $$;

                INSERT INTO "Exercises" ("UserId", "MuscleGroupId", "Name", "Description", "IsActive", "ImageReference")
                SELECT NULL, muscle_group."Id", catalog.name, NULL, TRUE, '/assets/img/treino/' || catalog.image
                FROM (VALUES
                    ('Peito', 'Supino reto máquina', 'peito_supino_reto_maquina.png'),
                    ('Peito', 'Supino inclinado máquina', 'peito_supino_inclinado_maquina.png'),
                    ('Costas', 'Remada máquina', 'costa_remada_maquina.png'),
                    ('Costas', 'Puxada frontal pegada aberta', 'costa_puxa_frontal_aberta.png'),
                    ('Bíceps', 'Rosca barra W', 'biceps_rosca_w.png')
                ) AS catalog(group_name, name, image)
                JOIN "MuscleGroups" AS muscle_group
                  ON muscle_group."UserId" IS NULL AND muscle_group."Name" = catalog.group_name AND muscle_group."IsActive"
                WHERE NOT EXISTS (
                    SELECT 1 FROM "Exercises" AS exercise
                    WHERE exercise."UserId" IS NULL AND exercise."MuscleGroupId" = muscle_group."Id" AND exercise."Name" = catalog.name
                );
                """);
        }
        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    RAISE EXCEPTION 'Não é possível reverter o catálogo compartilhado sem preservar seus relacionamentos e histórico.';
                END $$;
                """);
        }
    }
}
