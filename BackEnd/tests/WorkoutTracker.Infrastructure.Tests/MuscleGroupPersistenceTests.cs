using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.MuscleGroups;
using WorkoutTracker.Infrastructure.Identity;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Infrastructure.Tests;

public sealed class MuscleGroupPersistenceTests
{
    [Fact]
    public async Task MigrationAndRepository_PersistGroupsAndEnforceOwnership()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("workout_tracker_test")
            .WithUsername("admin")
            .WithPassword("test-only-password")
            .Build();
        await postgres.StartAsync();
        var options = new DbContextOptionsBuilder<WorkoutTrackerDbContext>()
            .UseNpgsql(postgres.GetConnectionString()).Options;
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        await using (var setup = new WorkoutTrackerDbContext(options))
        {
            await setup.Database.MigrateAsync();
            Assert.Empty(await setup.Database.GetPendingMigrationsAsync());
            setup.Users.AddRange(
                new WorkoutTrackerUser { Id = userA, Name = "A", TermsVersion = "1", PrivacyPolicyVersion = "1" },
                new WorkoutTrackerUser { Id = userB, Name = "B", TermsVersion = "1", PrivacyPolicyVersion = "1" });
            await setup.SaveChangesAsync();
        }

        MuscleGroupResponse first;
        MuscleGroupResponse second;
        await using (var context = new WorkoutTrackerDbContext(options))
        {
            var service = Service(context, userA);
            first = await service.CreateAsync("Peito", null, CancellationToken.None);
            second = await service.CreateAsync("Peito", "Duplicado", CancellationToken.None);
            Assert.NotEqual(first.Id, second.Id);
            Assert.True(first.IsActive);
            Assert.Null(first.ImageReference);
            Assert.NotNull(await service.UpdateAsync(first.Id, "Costas", "Alterado", CancellationToken.None));
            Assert.False((await service.SetActiveAsync(second.Id, false, CancellationToken.None))!.IsActive);
        }
        await using (var context = new WorkoutTrackerDbContext(options))
        {
            var service = Service(context, userA);
            var active = Assert.Single(await service.ListAsync(false, CancellationToken.None), item => !item.IsDefault);
            Assert.Equal("Costas", active.Name);
            Assert.Equal("Alterado", active.Description);
            Assert.Equal(2, (await service.ListAsync(true, CancellationToken.None)).Count(item => !item.IsDefault));
            Assert.False((await service.GetAsync(second.Id, CancellationToken.None))!.IsActive);
        }
        await using (var context = new WorkoutTrackerDbContext(options))
        {
            var service = Service(context, userB);
            var own = await service.CreateAsync("Peito", null, CancellationToken.None);
            Assert.Single(await service.ListAsync(true, CancellationToken.None), item => !item.IsDefault);
            Assert.Null(await service.GetAsync(first.Id, CancellationToken.None));
            Assert.Null(await service.GetAsync(second.Id, CancellationToken.None));
            Assert.Null(await service.UpdateAsync(first.Id, "Ataque", null, CancellationToken.None));
            Assert.Null(await service.SetActiveAsync(first.Id, false, CancellationToken.None));
            Assert.Null(await service.SetActiveAsync(second.Id, true, CancellationToken.None));
            Assert.NotNull(await service.GetAsync(own.Id, CancellationToken.None));
        }
        await using (var context = new WorkoutTrackerDbContext(options))
        {
            var service = Service(context, userA);
            Assert.True((await service.GetAsync(first.Id, CancellationToken.None))!.IsActive);
            Assert.True((await service.SetActiveAsync(second.Id, true, CancellationToken.None))!.IsActive);
            Assert.Equal(2, (await service.ListAsync(false, CancellationToken.None)).Count(item => !item.IsDefault));
        }
    }

    private static MuscleGroupService Service(WorkoutTrackerDbContext db, Guid user) =>
        new(new MuscleGroupRepository(db), new CurrentUser(user));

    private sealed class CurrentUser(Guid id) : ICurrentUser
    {
        public Guid? UserId => id;
        public Guid? SessionId => null;
    }
}
