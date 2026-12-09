using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkoutTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDefaultMuscleGroupImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (
                        SELECT catalog.name
                        FROM (VALUES ('Peito'), ('Costas'), ('Pernas'), ('Bíceps'), ('Tríceps'), ('Abdômen')) AS catalog(name)
                        LEFT JOIN "MuscleGroups" AS muscle_group
                          ON muscle_group."UserId" IS NULL AND muscle_group."Name" = catalog.name
                        GROUP BY catalog.name
                        HAVING COUNT(muscle_group."Id") <> 1
                           OR COUNT(muscle_group."ImageReference") <> 0
                    ) THEN
                        RAISE EXCEPTION 'Os grupos padrão para as imagens devem existir uma única vez e não ter imagem anterior.';
                    END IF;
                END $$;

                UPDATE "MuscleGroups" AS muscle_group
                SET "ImageReference" = '/assets/img/grupo_muscular/' || catalog.image || '.png'
                FROM (VALUES
                    ('Peito', 'peito'), ('Costas', 'costa'), ('Pernas', 'perna'),
                    ('Bíceps', 'biceps'), ('Tríceps', 'triceps'), ('Abdômen', 'abdominal')
                ) AS catalog(name, image)
                WHERE muscle_group."UserId" IS NULL AND muscle_group."Name" = catalog.name;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "MuscleGroups" AS muscle_group
                SET "ImageReference" = NULL
                FROM (VALUES
                    ('Peito', 'peito'), ('Costas', 'costa'), ('Pernas', 'perna'),
                    ('Bíceps', 'biceps'), ('Tríceps', 'triceps'), ('Abdômen', 'abdominal')
                ) AS catalog(name, image)
                WHERE muscle_group."UserId" IS NULL
                  AND muscle_group."Name" = catalog.name
                  AND muscle_group."ImageReference" = '/assets/img/grupo_muscular/' || catalog.image || '.png';
                """);
        }
    }
}
