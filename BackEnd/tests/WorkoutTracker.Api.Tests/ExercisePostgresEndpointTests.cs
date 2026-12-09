using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Buffers.Binary;
using ImageMagick;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Exercises;
using WorkoutTracker.Application.Features.MuscleGroups;
using WorkoutTracker.Application.Features.WorkoutGroups;
using WorkoutTracker.Application.Features.Workouts;
using WorkoutTracker.Application.Features.WorkoutExecution;
using WorkoutTracker.Domain.Entities;
using WorkoutTracker.Infrastructure.Identity;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Api.Tests;

public sealed class ExercisePostgresEndpointTests
{
    [Fact]
    public async Task Images_RequireOwnershipValidateFilesAndPreserveSnapshots()
    {
        var imagePath = Path.Combine(Path.GetTempPath(), $"wt-image-test-{Guid.NewGuid():N}");
        try
        {
            await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
                .WithDatabase("workout_tracker_test").WithUsername("admin").WithPassword("test-only-password").Build();
            await postgres.StartAsync();
            await using var factory = new MuscleGroupPostgresApiFactory(postgres.GetConnectionString(), imagePath);
            var userA = Guid.NewGuid();
            var userB = Guid.NewGuid();
            int groupId;
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<WorkoutTrackerDbContext>();
                await db.Database.MigrateAsync();
                db.Users.AddRange(
                    new WorkoutTrackerUser { Id = userA, Name = "A", TermsVersion = "1", PrivacyPolicyVersion = "1" },
                    new WorkoutTrackerUser { Id = userB, Name = "B", TermsVersion = "1", PrivacyPolicyVersion = "1" });
                var group = MuscleGroup.Create(userA, "Peito", null);
                db.MuscleGroups.Add(group);
                await db.SaveChangesAsync();
                groupId = group.Id;
            }

            using var a = factory.CreateClient();
            using var b = factory.CreateClient();
            using var anonymous = factory.CreateClient();
            var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
            a.DefaultRequestHeaders.Authorization = Token(issuer, userA);
            b.DefaultRequestHeaders.Authorization = Token(issuer, userB);
            var created = await a.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupId, name = "Pessoal" });
            var exercise = (await created.Content.ReadFromJsonAsync<ExerciseResponse>())!;
            var imageEndpoint = $"/api/exercises/{exercise.Id}/image";
            using var png = new MagickImage(MagickColors.Red, 1, 1);
            var bytes = png.ToByteArray(MagickFormat.Png);

            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PutAsync(imageEndpoint, Upload(bytes))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsync(imageEndpoint, Upload(bytes))).StatusCode);
            var defaultExercise = (await a.GetFromJsonAsync<ExerciseResponse[]>("/api/exercises"))!.First(item => item.IsDefault);
            Assert.Equal(HttpStatusCode.NotFound, (await a.PutAsync($"/api/exercises/{defaultExercise.Id}/image", Upload(bytes))).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await a.DeleteAsync($"/api/exercises/{defaultExercise.Id}/image")).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await a.PutAsync(imageEndpoint, Upload([1, 2, 3]))).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await a.PutAsync(imageEndpoint, Upload(new byte[10 * 1024 * 1024 + 1]))).StatusCode);
            var largeDimensions = WithPngDimensions(bytes, 10_001, 10_000);
            using (var probe = new MagickImage())
            {
                probe.Ping(largeDimensions);
                Assert.Equal(10_001u, probe.Width);
                Assert.Equal(10_000u, probe.Height);
            }
            Assert.Equal(HttpStatusCode.BadRequest, (await a.PutAsync(imageEndpoint, Upload(largeDimensions))).StatusCode);
            var atLimit = new byte[10 * 1024 * 1024];
            bytes.CopyTo(atLimit, 0);
            Assert.Equal(HttpStatusCode.OK, (await a.PutAsync(imageEndpoint, Upload(atLimit))).StatusCode);
            var first = await a.PutAsync(imageEndpoint, Upload(bytes));
            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
            var firstRef = (await first.Content.ReadFromJsonAsync<ExerciseResponse>())!.ImageReference!;
            Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(firstRef)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync(firstRef)).StatusCode);
            Assert.Equal(bytes, await a.GetByteArrayAsync(firstRef));

            var workoutGroup = (await (await a.PostAsJsonAsync("/api/workout-groups", new { name = "Treino" })).Content.ReadFromJsonAsync<WorkoutGroupResponse>())!;
            var workout = (await (await a.PostAsJsonAsync("/api/workouts", new {
                workoutGroupId = workoutGroup.Id, name = "A", order = 1,
                exercises = new[] { new { exerciseId = exercise.Id, order = 1, sets = 1, repetitions = "10", restSeconds = 60 } }
            })).Content.ReadFromJsonAsync<WorkoutResponse>())!;
            var execution = (await (await a.PostAsJsonAsync("/api/workout-executions", new { workoutId = workout.Id })).Content.ReadFromJsonAsync<WorkoutExecutionResponse>())!;
            Assert.Equal(firstRef, Assert.Single(execution.Exercises).ImageReference);

            using var jpeg = new MagickImage(MagickColors.Blue, 1, 1);
            var second = await a.PutAsync(imageEndpoint, Upload(jpeg.ToByteArray(MagickFormat.Jpeg)));
            Assert.Equal(HttpStatusCode.OK, second.StatusCode);
            Assert.NotEqual(firstRef, (await second.Content.ReadFromJsonAsync<ExerciseResponse>())!.ImageReference);
            Assert.Equal(HttpStatusCode.NotFound, (await b.DeleteAsync(imageEndpoint)).StatusCode);
            Assert.Equal(HttpStatusCode.NoContent, (await a.DeleteAsync(imageEndpoint)).StatusCode);
            Assert.Null((await a.GetFromJsonAsync<ExerciseResponse>($"/api/exercises/{exercise.Id}"))!.ImageReference);
            Assert.Equal(bytes, await a.GetByteArrayAsync(firstRef));
            Assert.Equal(firstRef, Assert.Single((await a.GetFromJsonAsync<WorkoutExecutionResponse>($"/api/workout-executions/{execution.Id}"))!.Exercises).ImageReference);
        }
        finally
        {
            if (Directory.Exists(imagePath)) Directory.Delete(imagePath, recursive: true);
        }
    }

    private static MultipartFormDataContent Upload(byte[] bytes)
    {
        var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent(bytes), "file", "imagem.png");
        return content;
    }

    private static byte[] WithPngDimensions(byte[] source, uint width, uint height)
    {
        var image = (byte[])source.Clone();
        BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(16, 4), width);
        BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(20, 4), height);
        uint crc = 0xffffffff;
        foreach (var value in image.AsSpan(12, 17))
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
                crc = (crc >> 1) ^ (0xedb88320u & (uint)-(int)(crc & 1));
        }
        BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(29, 4), ~crc);
        return image;
    }

    [Fact]
    public async Task Endpoints_EnforceValidationOwnershipAndLifecycle()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("workout_tracker_test")
            .WithUsername("admin")
            .WithPassword("test-only-password")
            .Build();
        await postgres.StartAsync();
        await using var factory = new MuscleGroupPostgresApiFactory(postgres.GetConnectionString());
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        int groupA, groupA2, inactiveGroup, groupB;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<WorkoutTrackerDbContext>();
            await db.Database.MigrateAsync();
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            db.Users.AddRange(
                new WorkoutTrackerUser { Id = userA, Name = "A", TermsVersion = "1", PrivacyPolicyVersion = "1" },
                new WorkoutTrackerUser { Id = userB, Name = "B", TermsVersion = "1", PrivacyPolicyVersion = "1" });
            var a = MuscleGroup.Create(userA, "Peito", null);
            var a2 = MuscleGroup.Create(userA, "Costas", null);
            var inactive = MuscleGroup.Create(userA, "Inativo", null);
            inactive.SetActive(false);
            var b = MuscleGroup.Create(userB, "Outro", null);
            db.MuscleGroups.AddRange(a, a2, inactive, b);
            await db.SaveChangesAsync();
            groupA = a.Id;
            groupA2 = a2.Id;
            inactiveGroup = inactive.Id;
            groupB = b.Id;
        }

        using var aClient = factory.CreateClient();
        using var bClient = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await aClient.GetAsync("/api/exercises")).StatusCode);
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        aClient.DefaultRequestHeaders.Authorization = Token(issuer, userA);
        bClient.DefaultRequestHeaders.Authorization = Token(issuer, userB);

        var defaultsA = (await aClient.GetFromJsonAsync<ExerciseResponse[]>("/api/exercises"))!.Where(item => item.IsDefault).ToArray();
        var defaultsB = (await bClient.GetFromJsonAsync<ExerciseResponse[]>("/api/exercises"))!.Where(item => item.IsDefault).ToArray();
        Assert.Equal(42, defaultsA.Length);
        Assert.Equal(defaultsA.Select(item => item.Id), defaultsB.Select(item => item.Id));
        foreach (var expected in new (string Group, string Name, string? Image)[]
        {
            ("Pernas", "Agachamento máquina", "/assets/img/treino/perna_aganhamento_maquina.png"),
            ("Pernas", "Agachamento invertido máquina", "/assets/img/treino/perna_agachamento_maquina_invertido.png"),
            ("Pernas", "Panturrilha sentado", "/assets/img/treino/perna_panturrilha_sentado.png"),
            ("Costas", "Remada unilateral máquina", "/assets/img/treino/costa_remada_unilateral_maquina.png"),
            ("Costas", "Pullover na polia", "/assets/img/treino/costa_pullover_polia.png"),
            ("Costas", "Remada curvada polia", "/assets/img/treino/costa_remada_curvada_polia.png"),
            ("Tríceps", "Tríceps invertido polia", "/assets/img/treino/triceps_invertido_polia.png")
        })
        {
            var item = Assert.Single(defaultsA, exercise => exercise.Name == expected.Name && exercise.MuscleGroupName == expected.Group);
            Assert.True(item.IsActive);
            Assert.Equal(expected.Image, item.ImageReference);
            Assert.Equal(HttpStatusCode.NotFound, (await bClient.PutAsJsonAsync($"/api/exercises/{item.Id}", new { muscleGroupId = item.MuscleGroupId, name = "Mudança" })).StatusCode);
        }
        foreach (var expected in new (string Group, string Name, string Image)[]
        {
            ("Peito", "Supino reto máquina", "peito_supino_reto_maquina.png"),
            ("Peito", "Supino inclinado máquina", "peito_supino_inclinado_maquina.png"),
            ("Costas", "Remada máquina", "costa_remada_maquina.png"),
            ("Costas", "Puxada frontal pegada aberta", "costa_puxa_frontal_aberta.png"),
            ("Bíceps", "Rosca barra W", "biceps_rosca_w.png")
        })
        {
            var item = Assert.Single(defaultsA, exercise => exercise.Name == expected.Name && exercise.MuscleGroupName == expected.Group);
            Assert.True(item.IsActive);
            Assert.Equal($"/assets/img/treino/{expected.Image}", item.ImageReference);
            Assert.Equal(HttpStatusCode.NotFound, (await aClient.PutAsJsonAsync($"/api/exercises/{item.Id}", new { muscleGroupId = item.MuscleGroupId, name = "Mudança" })).StatusCode);
        }
        var newCatalog = new (string Group, string Name, string Image)[]
        {
            ("Bíceps", "Rosca direta", "biceps_rosca_direta.png"),
            ("Bíceps", "Rosca alternada", "biceps_rosca_alternada.png"),
            ("Bíceps", "Rosca martelo", "biceps_rosca_martelo.png"),
            ("Bíceps", "Rosca Scott", "biceps_rosca_scott.png"),
            ("Tríceps", "Tríceps na polia", "triceps_polia.png"),
            ("Tríceps", "Tríceps testa", "triceps_testa.png"),
            ("Tríceps", "Tríceps francês", "triceps_frances.png"),
            ("Tríceps", "Mergulho em paralelas", "triceps_mergulho.png"),
            ("Abdômen", "Abdominal supra", "abdominal_supra.png"),
            ("Abdômen", "Abdominal infra", "abdominal_infra.png"),
            ("Abdômen", "Prancha", "abdominal_prancha.png"),
            ("Abdômen", "Russian twist", "abdominal_russian_twist.png")
        };
        foreach (var expected in newCatalog)
        {
            var item = Assert.Single(defaultsA, exercise => exercise.Name == expected.Name && exercise.MuscleGroupName == expected.Group);
            Assert.True(item.IsActive);
            Assert.False(string.IsNullOrWhiteSpace(item.Description));
            Assert.Equal($"/assets/img/treino/{expected.Image}", item.ImageReference);
        }
        var newDefault = Assert.Single(defaultsA, item => item.Name == "Rosca direta");
        Assert.Equal("Em pé com barra, flexione os cotovelos trazendo a barra até o peito.", newDefault.Description);
        Assert.Equal(HttpStatusCode.NotFound, (await aClient.PutAsJsonAsync($"/api/exercises/{newDefault.Id}", new { muscleGroupId = newDefault.MuscleGroupId, name = "Mudança" })).StatusCode);
        var defaultExercise = Assert.Single(defaultsA, item => item.Name == "Supino reto");
        Assert.Equal("/assets/img/treino/peito_supino_reto.png", defaultExercise.ImageReference);
        Assert.False(string.IsNullOrWhiteSpace(defaultExercise.Description));
        Assert.Equal(HttpStatusCode.NotFound, (await aClient.PutAsJsonAsync($"/api/exercises/{defaultExercise.Id}", new { muscleGroupId = defaultExercise.MuscleGroupId, name = "Mudança" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bClient.PutAsJsonAsync($"/api/exercises/{defaultExercise.Id}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await bClient.GetAsync($"/api/exercises/{defaultExercise.Id}/history")).StatusCode);
        var groups = (await aClient.GetFromJsonAsync<MuscleGroupResponse[]>("/api/muscle-groups"))!;
        foreach (var groupName in new[] { "Bíceps", "Tríceps", "Abdômen" })
        {
            var group = Assert.Single(groups, item => item.IsDefault && item.Name == groupName);
            Assert.True(group.IsActive);
            Assert.All(defaultsA.Where(item => item.MuscleGroupName == groupName), item => Assert.Equal(group.Id, item.MuscleGroupId));
        }
        var defaultGroup = Assert.Single(groups, item => item.IsDefault && item.Name == "Peito");
        Assert.Equal(defaultExercise.MuscleGroupId, defaultGroup.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await aClient.PutAsJsonAsync($"/api/muscle-groups/{defaultGroup.Id}", new { name = "Mudança" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bClient.PutAsJsonAsync($"/api/muscle-groups/{defaultGroup.Id}/active", new { isActive = false })).StatusCode);
        var personalOnDefault = await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = defaultGroup.Id, name = "Pessoal" });
        Assert.Equal(HttpStatusCode.Created, personalOnDefault.StatusCode);
        var personal = (await personalOnDefault.Content.ReadFromJsonAsync<ExerciseResponse>())!;
        Assert.False(personal.IsDefault);
        Assert.Equal(HttpStatusCode.NotFound, (await bClient.GetAsync($"/api/exercises/{personal.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await aClient.PutAsJsonAsync($"/api/exercises/{personal.Id}/active", new { isActive = false })).StatusCode);

        var groupResponse = await aClient.PostAsJsonAsync("/api/workout-groups", new { name = "Rotina" });
        Assert.Equal(HttpStatusCode.Created, groupResponse.StatusCode);
        var workoutGroup = (await groupResponse.Content.ReadFromJsonAsync<WorkoutGroupResponse>())!;
        var workoutResponse = await aClient.PostAsJsonAsync("/api/workouts", new {
            workoutGroupId = workoutGroup.Id, name = "Treino", order = 1,
            exercises = new[] { new { exerciseId = defaultExercise.Id, order = 1, sets = 1, repetitions = "10", restSeconds = 60 } }
        });
        Assert.Equal(HttpStatusCode.Created, workoutResponse.StatusCode);
        var workout = (await workoutResponse.Content.ReadFromJsonAsync<WorkoutResponse>())!;
        Assert.Equal(defaultExercise.ImageReference, Assert.Single(workout.Exercises).ImageReference);
        var startResponse = await aClient.PostAsJsonAsync("/api/workout-executions", new { workoutId = workout.Id });
        Assert.Equal(HttpStatusCode.Created, startResponse.StatusCode);
        var execution = (await startResponse.Content.ReadFromJsonAsync<WorkoutExecutionResponse>())!;
        var executionExercise = Assert.Single(execution.Exercises);
        Assert.Equal(defaultExercise.ImageReference, executionExercise.ImageReference);
        Assert.Equal(HttpStatusCode.OK, (await aClient.PutAsJsonAsync(
            $"/api/workout-executions/{execution.Id}/exercises/{executionExercise.Id}/sets/1", new { load = 10, repetitions = 10 })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await aClient.PostAsync($"/api/workout-executions/{execution.Id}/finish", null)).StatusCode);
        Assert.Single((await aClient.GetFromJsonAsync<ExerciseHistoryResponse[]>($"/api/exercises/{defaultExercise.Id}/history"))!);
        Assert.Empty((await bClient.GetFromJsonAsync<ExerciseHistoryResponse[]>($"/api/exercises/{defaultExercise.Id}/history"))!);

        Assert.Equal(HttpStatusCode.BadRequest, (await aClient.PostAsJsonAsync("/api/exercises", new { name = "Supino" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupA, name = " " })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupA, name = new string('x', 101) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupA, name = "Supino", description = new string('x', 501) })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupA, name = "Supino", imageReference = "outra-conta" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = int.MaxValue, name = "Supino" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupB, name = "Supino" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = inactiveGroup, name = "Supino" })).StatusCode);

        var created = await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupA, name = "Supino", userId = userB });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var first = (await created.Content.ReadFromJsonAsync<ExerciseResponse>())!;
        Assert.Equal($"/api/exercises/{first.Id}", created.Headers.Location!.PathAndQuery);
        Assert.True(first.IsActive);
        Assert.Equal("Peito", first.MuscleGroupName);
        Assert.Null(first.ImageReference);
        var duplicate = await aClient.PostAsJsonAsync("/api/exercises", new { muscleGroupId = groupA, name = "Supino" });
        Assert.Equal(HttpStatusCode.Created, duplicate.StatusCode);
        Assert.Equal(2, (await aClient.GetFromJsonAsync<ExerciseResponse[]>("/api/exercises"))!.Count(item => !item.IsDefault));
        Assert.DoesNotContain((await bClient.GetFromJsonAsync<ExerciseResponse[]>("/api/exercises?includeInactive=true"))!, item => !item.IsDefault);
        Assert.Equal(HttpStatusCode.NotFound, (await bClient.GetAsync($"/api/exercises/{first.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bClient.PutAsJsonAsync($"/api/exercises/{first.Id}", new { muscleGroupId = groupB, name = "Ataque" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bClient.PutAsJsonAsync($"/api/exercises/{first.Id}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}", new { muscleGroupId = groupB, name = "Ataque" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}", new { muscleGroupId = int.MaxValue, name = "Ataque" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}", new { muscleGroupId = inactiveGroup, name = "Ataque" })).StatusCode);

        var updated = await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}", new { muscleGroupId = groupA2, name = "Remada", description = "Dorsal" });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var response = (await updated.Content.ReadFromJsonAsync<ExerciseResponse>())!;
        Assert.Equal(groupA2, response.MuscleGroupId);
        Assert.Equal("Costas", response.MuscleGroupName);
        Assert.Equal("Remada", (await aClient.GetFromJsonAsync<ExerciseResponse>($"/api/exercises/{first.Id}"))!.Name);
        Assert.Equal(HttpStatusCode.BadRequest, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}/active", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}/active", new { isActive = false })).StatusCode);
        Assert.Single((await aClient.GetFromJsonAsync<ExerciseResponse[]>("/api/exercises"))!, item => !item.IsDefault);
        Assert.Equal(3, (await aClient.GetFromJsonAsync<ExerciseResponse[]>("/api/exercises?includeInactive=true"))!.Count(item => !item.IsDefault));
        Assert.False((await aClient.GetFromJsonAsync<ExerciseResponse>($"/api/exercises/{first.Id}"))!.IsActive);
        Assert.Equal(HttpStatusCode.NotFound, (await bClient.PutAsJsonAsync($"/api/exercises/{first.Id}/active", new { isActive = true })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}/active", new { isActive = true })).StatusCode);
        Assert.Equal(2, (await aClient.GetFromJsonAsync<ExerciseResponse[]>("/api/exercises"))!.Count(item => !item.IsDefault));

        Assert.Equal(HttpStatusCode.OK, (await aClient.PutAsJsonAsync($"/api/muscle-groups/{groupA2}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}", new { muscleGroupId = groupA2, name = "Remada" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}/active", new { isActive = false })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await aClient.PutAsJsonAsync($"/api/exercises/{first.Id}/active", new { isActive = true })).StatusCode);
        Assert.Equal("Costas", (await aClient.GetFromJsonAsync<ExerciseResponse>($"/api/exercises/{first.Id}"))!.MuscleGroupName);
    }

    private static AuthenticationHeaderValue Token(ITokenIssuer issuer, Guid userId)
    {
        var account = new AccountRecord(userId, "Teste", "test@example.test", true, true, DateTimeOffset.UtcNow, null);
        return new AuthenticationHeaderValue("Bearer", issuer.Issue(account, Guid.NewGuid()).Value);
    }
}
