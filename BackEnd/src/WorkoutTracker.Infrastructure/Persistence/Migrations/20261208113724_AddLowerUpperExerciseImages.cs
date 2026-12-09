using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkoutTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLowerUpperExerciseImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (
                        SELECT catalog.group_name, catalog.name
                        FROM (VALUES
                            ('Costas', 'Remada unilateral máquina'),
                            ('Costas', 'Pullover barra'),
                            ('Costas', 'Remada curvada polia'),
                            ('Tríceps', 'Tríceps invertido polia')
                        ) AS catalog(group_name, name)
                        LEFT JOIN "MuscleGroups" AS muscle_group
                          ON muscle_group."UserId" IS NULL AND muscle_group."Name" = catalog.group_name
                        LEFT JOIN "Exercises" AS exercise
                          ON exercise."UserId" IS NULL AND exercise."MuscleGroupId" = muscle_group."Id" AND exercise."Name" = catalog.name
                        GROUP BY catalog.group_name, catalog.name
                        HAVING COUNT(exercise."Id") <> 1 OR COUNT(exercise."ImageReference") <> 0
                    ) OR EXISTS (
                        SELECT 1 FROM "Exercises" AS exercise
                        JOIN "MuscleGroups" AS muscle_group ON muscle_group."Id" = exercise."MuscleGroupId"
                        WHERE exercise."UserId" IS NULL AND muscle_group."UserId" IS NULL
                          AND muscle_group."Name" = 'Costas' AND exercise."Name" = 'Pullover na polia'
                    ) THEN
                        RAISE EXCEPTION 'Os exercícios padrão esperados não existem uma única vez sem imagem, ou já existe Pullover na polia.';
                    END IF;
                END $$;

                UPDATE "Exercises" AS exercise
                SET "Name" = catalog.new_name, "ImageReference" = '/assets/img/treino/' || catalog.image
                FROM "MuscleGroups" AS muscle_group,
                    (VALUES
                        ('Costas', 'Remada unilateral máquina', 'Remada unilateral máquina', 'costa_remada_unilateral_maquina.png'),
                        ('Costas', 'Pullover barra', 'Pullover na polia', 'costa_pullover_polia.png'),
                        ('Costas', 'Remada curvada polia', 'Remada curvada polia', 'costa_remada_curvada_polia.png'),
                        ('Tríceps', 'Tríceps invertido polia', 'Tríceps invertido polia', 'triceps_invertido_polia.png')
                    ) AS catalog(group_name, old_name, new_name, image)
                WHERE exercise."UserId" IS NULL AND exercise."MuscleGroupId" = muscle_group."Id"
                  AND muscle_group."UserId" IS NULL AND muscle_group."Name" = catalog.group_name
                  AND exercise."Name" = catalog.old_name;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    RAISE EXCEPTION 'A reversão exige tratamento manual para preservar os dados e o histórico.';
                END $$;
                """);
        }
    }
}
