using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkoutTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddArmAndAbdominalCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF EXISTS (
                        SELECT 1 FROM "MuscleGroups"
                        WHERE "UserId" IS NULL AND "Name" IN ('Bíceps', 'Tríceps', 'Abdômen')
                        GROUP BY "Name" HAVING COUNT(*) > 1
                    ) THEN
                        RAISE EXCEPTION 'Há grupos musculares padrão duplicados para o novo catálogo.';
                    END IF;
                    IF EXISTS (
                        SELECT 1 FROM "MuscleGroups"
                        WHERE "UserId" IS NULL AND NOT "IsActive" AND "Name" IN ('Bíceps', 'Tríceps', 'Abdômen')
                    ) THEN
                        RAISE EXCEPTION 'Há grupos musculares padrão inativos para o novo catálogo.';
                    END IF;
                    IF EXISTS (
                        SELECT 1 FROM "Exercises" AS exercise
                        JOIN "MuscleGroups" AS muscle_group ON muscle_group."Id" = exercise."MuscleGroupId"
                        WHERE exercise."UserId" IS NULL AND muscle_group."UserId" IS NULL
                          AND (muscle_group."Name", exercise."Name") IN (
                            ('Bíceps', 'Rosca direta'), ('Bíceps', 'Rosca alternada'),
                            ('Bíceps', 'Rosca martelo'), ('Bíceps', 'Rosca Scott'),
                            ('Tríceps', 'Tríceps na polia'), ('Tríceps', 'Tríceps testa'),
                            ('Tríceps', 'Tríceps francês'), ('Tríceps', 'Mergulho em paralelas'),
                            ('Abdômen', 'Abdominal supra'), ('Abdômen', 'Abdominal infra'),
                            ('Abdômen', 'Prancha'), ('Abdômen', 'Russian twist')
                          )
                    ) THEN
                        RAISE EXCEPTION 'Já existem exercícios padrão com os mesmos nomes do novo catálogo.';
                    END IF;
                END $$;

                INSERT INTO "MuscleGroups" ("UserId", "Name", "Description", "IsActive", "ImageReference")
                SELECT NULL, catalog.name, NULL, TRUE, NULL
                FROM (VALUES ('Bíceps'), ('Tríceps'), ('Abdômen')) AS catalog(name)
                WHERE NOT EXISTS (
                    SELECT 1 FROM "MuscleGroups" AS muscle_group
                    WHERE muscle_group."UserId" IS NULL AND muscle_group."Name" = catalog.name
                );

                INSERT INTO "Exercises" ("UserId", "MuscleGroupId", "Name", "Description", "IsActive", "ImageReference")
                SELECT NULL, muscle_group."Id", catalog.name, catalog.description, TRUE,
                       '/assets/img/treino/' || catalog.image || '.png'
                FROM (VALUES
                    ('Bíceps', 'Rosca direta', 'Em pé com barra, flexione os cotovelos trazendo a barra até o peito.', 'biceps_rosca_direta'),
                    ('Bíceps', 'Rosca alternada', 'Em pé com halteres, flexione um braço de cada vez.', 'biceps_rosca_alternada'),
                    ('Bíceps', 'Rosca martelo', 'Segure os halteres na vertical e flexione os cotovelos.', 'biceps_rosca_martelo'),
                    ('Bíceps', 'Rosca Scott', 'No banco Scott, flexione os braços isolando o bíceps.', 'biceps_rosca_scott'),
                    ('Tríceps', 'Tríceps na polia', 'Na polia alta, empurre a barra/corda para baixo estendendo os cotovelos.', 'triceps_polia'),
                    ('Tríceps', 'Tríceps testa', 'Deitado, flexione os cotovelos levando a barra até a testa e estenda.', 'triceps_testa'),
                    ('Tríceps', 'Tríceps francês', 'Sentado, segure um halter atrás da cabeça e estenda os cotovelos.', 'triceps_frances'),
                    ('Tríceps', 'Mergulho em paralelas', 'Suspenso nas paralelas, flexione os cotovelos e empurre o corpo para cima.', 'triceps_mergulho'),
                    ('Abdômen', 'Abdominal supra', 'Deitado, eleve o tronco flexionando o abdômen.', 'abdominal_supra'),
                    ('Abdômen', 'Abdominal infra', 'Deitado, eleve as pernas até 90° contraindo o abdômen.', 'abdominal_infra'),
                    ('Abdômen', 'Prancha', 'Apoie-se nos antebraços e pés, mantendo o corpo reto e contraído.', 'abdominal_prancha'),
                    ('Abdômen', 'Russian twist', 'Sentado, gire o tronco de um lado para o outro com ou sem peso.', 'abdominal_russian_twist')
                ) AS catalog(group_name, name, description, image)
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
