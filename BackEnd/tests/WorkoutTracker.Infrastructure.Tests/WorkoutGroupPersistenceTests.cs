using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.WorkoutGroups;
using WorkoutTracker.Domain.Entities;
using WorkoutTracker.Infrastructure.Identity;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Infrastructure.Tests;

public sealed class WorkoutGroupPersistenceTests
{
    [Fact]
    public async Task MigrationAndRepository_EnforceOwnershipAndConcurrentSelection()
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
            setup.Users.AddRange(
                new WorkoutTrackerUser { Id = userA, Name = "A", TermsVersion = "1", PrivacyPolicyVersion = "1" },
                new WorkoutTrackerUser { Id = userB, Name = "B", TermsVersion = "1", PrivacyPolicyVersion = "1" });
            await setup.SaveChangesAsync();
        }

        async Task<WorkoutGroupResponse> CreateAsync(Guid user, string name)
        {
            await using var context = new WorkoutTrackerDbContext(options);
            return await Service(context, user).CreateAsync(name, null, CancellationToken.None);
        }

        var created = await Task.WhenAll(CreateAsync(userA, "Mesmo"), CreateAsync(userA, "Mesmo"));
        Assert.Single(created, group => group.IsCurrent);
        var bGroup = await CreateAsync(userB, "B");
        Assert.True(bGroup.IsCurrent);
        await using (var context = new WorkoutTrackerDbContext(options))
        {
            var service = Service(context, userB);
            Assert.Single(await service.ListAsync(CancellationToken.None));
            Assert.Null(await service.GetAsync(created[0].Id, CancellationToken.None));
            Assert.Null(await service.UpdateAsync(created[0].Id, "Ataque", null, CancellationToken.None));
            Assert.Null(await service.SetActiveAsync(created[0].Id, false, CancellationToken.None));
            Assert.Equal(SelectionStatus.NotFound, (await service.SelectAsync(created[0].Id, CancellationToken.None)).Status);
        }

        async Task SelectAsync(int id)
        {
            await using var context = new WorkoutTrackerDbContext(options);
            Assert.Equal(SelectionStatus.Selected, (await Service(context, userA).SelectAsync(id, CancellationToken.None)).Status);
        }
        await Task.WhenAll(SelectAsync(created[0].Id), SelectAsync(created[1].Id));
        await using (var context = new WorkoutTrackerDbContext(options))
        {
            var service = Service(context, userA);
            var groups = await service.ListAsync(CancellationToken.None);
            var current = Assert.Single(groups, group => group.IsCurrent);
            Assert.NotNull(await service.SetActiveAsync(current.Id, false, CancellationToken.None));
        }
        await using (var context = new WorkoutTrackerDbContext(options))
        {
            var service = Service(context, userA);
            var groups = await service.ListAsync(CancellationToken.None);
            Assert.DoesNotContain(groups, group => group.IsCurrent);
            var inactive = Assert.Single(groups, group => !group.IsActive);
            Assert.Equal(SelectionStatus.Inactive, (await service.SelectAsync(inactive.Id, CancellationToken.None)).Status);
            await service.SetActiveAsync(inactive.Id, true, CancellationToken.None);
            Assert.False((await service.GetAsync(inactive.Id, CancellationToken.None))!.IsCurrent);
        }
        await using (var context = new WorkoutTrackerDbContext(options))
        {
            var first = WorkoutGroup.Create(userA, "Direto 1", null);
            var second = WorkoutGroup.Create(userA, "Direto 2", null);
            first.Select();
            second.Select();
            context.WorkoutGroups.AddRange(first, second);
            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
    }

    private static WorkoutGroupService Service(WorkoutTrackerDbContext db, Guid user) =>
        new(new WorkoutGroupRepository(db), new CurrentUser(user));

    private sealed class CurrentUser(Guid id) : ICurrentUser
    {
        public Guid? UserId => id;
        public Guid? SessionId => null;
    }
}
