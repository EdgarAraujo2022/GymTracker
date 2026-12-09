using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkoutTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLowerUpperExerciseCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (
                        SELECT expected.name FROM (VALUES ('Pernas'), ('Costas'), ('Tríceps')) AS expected(name)
                        LEFT JOIN "MuscleGroups" AS muscle_group
                          ON muscle_group."UserId" IS NULL AND muscle_group."Name" = expected.name
                        GROUP BY expected.name
                        HAVING COUNT(muscle_group."Id") <> 1 OR NOT BOOL_AND(muscle_group."IsActive")
                    ) THEN
                        RAISE EXCEPTION 'Os grupos padrão Pernas, Costas e Tríceps devem existir uma única vez e estar ativos.';
                    END IF;
                    IF EXISTS (
                        SELECT 1 FROM "Exercises" AS exercise
                        JOIN "MuscleGroups" AS muscle_group ON muscle_group."Id" = exercise."MuscleGroupId"
                        WHERE exercise."UserId" IS NULL AND muscle_group."UserId" IS NULL
                          AND (muscle_group."Name", exercise."Name") IN (
                            ('Pernas', 'Agachamento máquina'), ('Pernas', 'Agachamento invertido máquina'),
                            ('Pernas', 'Panturrilha sentado'), ('Costas', 'Remada unilateral máquina'),
                            ('Costas', 'Pullover barra'), ('Costas', 'Remada curvada polia'),
                            ('Tríceps', 'Tríceps invertido polia')
                          )
                    ) THEN
                        RAISE EXCEPTION 'Já existem exercícios padrão com os mesmos nomes do novo catálogo.';
                    END IF;
                END $$;

                INSERT INTO "Exercises" ("UserId", "MuscleGroupId", "Name", "Description", "IsActive", "ImageReference")
                SELECT NULL, muscle_group."Id", catalog.name, NULL, TRUE, catalog.image
                FROM (VALUES
                    ('Pernas', 'Agachamento máquina', '/assets/img/treino/perna_aganhamento_maquina.png'),
                    ('Pernas', 'Agachamento invertido máquina', '/assets/img/treino/perna_agachamento_maquina_invertido.png'),
                    ('Pernas', 'Panturrilha sentado', '/assets/img/treino/perna_panturrilha_sentado.png'),
                    ('Costas', 'Remada unilateral máquina', NULL),
                    ('Costas', 'Pullover barra', NULL),
                    ('Costas', 'Remada curvada polia', NULL),
                    ('Tríceps', 'Tríceps invertido polia', NULL)
                ) AS catalog(group_name, name, image)
                JOIN "MuscleGroups" AS muscle_group
                  ON muscle_group."UserId" IS NULL AND muscle_group."Name" = catalog.group_name;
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
