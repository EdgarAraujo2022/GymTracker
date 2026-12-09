using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WorkoutTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStretchingAndCardioGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    IF (SELECT COUNT(*) FROM "MuscleGroups" WHERE "UserId" IS NULL AND "Name" = 'Ombros') <> 1
                       OR EXISTS (SELECT 1 FROM "MuscleGroups" WHERE "UserId" IS NULL AND "Name" = 'Ombros' AND "ImageReference" IS NOT NULL) THEN
                        RAISE EXCEPTION 'O grupo padrão Ombros deve existir uma única vez e não ter imagem anterior.';
                    END IF;
                    IF EXISTS (SELECT 1 FROM "MuscleGroups" WHERE "UserId" IS NULL AND "Name" IN ('Alongamento', 'Cardio')) THEN
                        RAISE EXCEPTION 'Já existe um grupo padrão de Alongamento ou Cardio.';
                    END IF;
                END $$;

                UPDATE "MuscleGroups"
                SET "ImageReference" = '/assets/img/grupo_muscular/ombro.png'
                WHERE "UserId" IS NULL AND "Name" = 'Ombros';

                INSERT INTO "MuscleGroups" ("UserId", "Name", "Description", "IsActive", "ImageReference")
                VALUES (NULL, 'Alongamento', NULL, TRUE, '/assets/img/grupo_muscular/alongamento.png'),
                       (NULL, 'Cardio', NULL, TRUE, '/assets/img/grupo_muscular/cardio.png');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$ BEGIN
                    RAISE EXCEPTION 'Não é possível reverter os grupos compartilhados sem preservar seus relacionamentos e histórico.';
                END $$;
                """);
        }
    }
}
