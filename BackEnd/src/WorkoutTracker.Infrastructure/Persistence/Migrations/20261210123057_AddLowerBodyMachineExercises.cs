using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkoutTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLowerBodyMachineExercises : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (
                        SELECT expected.name FROM (VALUES ('Pernas')) AS expected(name)
                        LEFT JOIN "MuscleGroups" AS muscle_group
                          ON muscle_group."UserId" IS NULL AND muscle_group."Name" = expected.name
                        GROUP BY expected.name
                        HAVING COUNT(muscle_group."Id") <> 1 OR NOT BOOL_AND(muscle_group."IsActive")
                    ) THEN
                        RAISE EXCEPTION 'O grupo padrão Pernas deve existir uma única vez e estar ativo.';
                    END IF;
                    IF EXISTS (
                        SELECT catalog.group_name, catalog.name
                        FROM (VALUES
                            ('Pernas', 'Afundo', 'perna_afundo.png'),
                            ('Pernas', 'Adutora', 'perna_adutora.png'),
                            ('Pernas', 'Mesa flexora', 'perna_mesa_flexora.png'),
                            ('Pernas', 'Stiff halteres', 'perna_stiff_halteres.png'),
                            ('Pernas', 'Hip thrust', 'perna_hip_thrust.png'),
                            ('Pernas', 'Abdutora', 'perna_abdutora.png')
                        ) AS catalog(group_name, name, image)
                        LEFT JOIN "MuscleGroups" AS muscle_group
                          ON muscle_group."UserId" IS NULL AND muscle_group."Name" = catalog.group_name
                        LEFT JOIN "Exercises" AS exercise
                          ON exercise."UserId" IS NULL AND exercise."MuscleGroupId" = muscle_group."Id" AND exercise."Name" = catalog.name
                        GROUP BY catalog.group_name, catalog.name, catalog.image
                        HAVING COUNT(exercise."Id") > 1 OR BOOL_OR(
                            exercise."Id" IS NOT NULL
                            AND (NOT exercise."IsActive" OR exercise."ImageReference" IS DISTINCT FROM '/assets/img/treino/' || catalog.image)
                        )
                    ) THEN
                        RAISE EXCEPTION 'Os exercícios padrão existentes divergem do catálogo ou estão duplicados.';
                    END IF;
                END $$;

                INSERT INTO "Exercises" ("UserId", "MuscleGroupId", "Name", "Description", "IsActive", "ImageReference")
                SELECT NULL, muscle_group."Id", catalog.name, NULL, TRUE, '/assets/img/treino/' || catalog.image
                FROM (VALUES
                    ('Pernas', 'Afundo', 'perna_afundo.png'),
                    ('Pernas', 'Adutora', 'perna_adutora.png'),
                    ('Pernas', 'Mesa flexora', 'perna_mesa_flexora.png'),
                    ('Pernas', 'Stiff halteres', 'perna_stiff_halteres.png'),
                    ('Pernas', 'Hip thrust', 'perna_hip_thrust.png'),
                    ('Pernas', 'Abdutora', 'perna_abdutora.png')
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
