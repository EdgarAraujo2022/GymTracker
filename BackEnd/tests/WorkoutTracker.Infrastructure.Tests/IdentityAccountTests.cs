using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Infrastructure.Identity;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Infrastructure.Tests;

public sealed class IdentityAccountTests
{
    [Fact]
    public async Task IdentityAccount_ValidatesPasswordHashesCredentialsAndConsumesTokens()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:16-alpine")
            .WithDatabase("workout_tracker_test")
            .WithUsername("admin")
            .WithPassword("test-only-password")
            .Build();
        await postgres.StartAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthentication();
        services.AddDataProtection();
        services.AddSingleton<IClock, FixedClock>();
        services.AddDbContext<WorkoutTrackerDbContext>(options => options.UseNpgsql(
            postgres.GetConnectionString(),
            postgresOptions => postgresOptions.MigrationsAssembly(typeof(WorkoutTrackerDbContext).Assembly.FullName)));
        services.AddIdentityCore<WorkoutTrackerUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequiredUniqueChars = 1;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<WorkoutTrackerDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<WorkoutTrackerDbContext>();
        await dbContext.Database.MigrateAsync();
        var accountService = new IdentityUserAccountService(
            scope.ServiceProvider.GetRequiredService<UserManager<WorkoutTrackerUser>>(),
            scope.ServiceProvider.GetRequiredService<SignInManager<WorkoutTrackerUser>>(),
            scope.ServiceProvider.GetRequiredService<IClock>());
        var now = DateTimeOffset.UtcNow;

        var weakPassword = await accountService.CreateAsync(
            new CreateUserAccountCommand("Ada", "ada@example.test", "short", now, "terms-1", "privacy-1"),
            CancellationToken.None);
        Assert.False(weakPassword.Succeeded);
        Assert.Contains("PasswordTooShort", weakPassword.Errors);

        var created = await accountService.CreateAsync(
            new CreateUserAccountCommand("Ada", "ada@example.test", "long-enough", now, "terms-1", "privacy-1"),
            CancellationToken.None);
        Assert.True(created.Succeeded);
        Assert.NotNull(created.Account);

        var duplicate = await accountService.CreateAsync(
            new CreateUserAccountCommand("Ada Two", "ADA@example.test", "long-enough", now, "terms-1", "privacy-1"),
            CancellationToken.None);
        Assert.True(duplicate.EmailAlreadyExists);

        var user = await dbContext.Users.SingleAsync();
        Assert.NotEqual("long-enough", user.PasswordHash);
        Assert.False(user.EmailConfirmed);
        Assert.True(await scope.ServiceProvider.GetRequiredService<UserManager<WorkoutTrackerUser>>()
            .CheckPasswordAsync(user, "long-enough"));

        var confirmationToken = await accountService.GenerateEmailConfirmationTokenAsync(user.Id, CancellationToken.None);
        Assert.NotNull(confirmationToken);
        Assert.True((await accountService.ConfirmEmailAsync(user.Id, confirmationToken, CancellationToken.None)).Succeeded);
        Assert.False((await accountService.ConfirmEmailAsync(user.Id, confirmationToken, CancellationToken.None)).Succeeded);
        Assert.True(await accountService.CheckPasswordAsync(user.Id, "long-enough", CancellationToken.None));

        var resetToken = await accountService.GeneratePasswordResetTokenAsync(user.Email!, CancellationToken.None);
        Assert.NotNull(resetToken);
        Assert.True((await accountService.ResetPasswordAsync(user.Email!, resetToken, "another-password", CancellationToken.None)).Succeeded);
        Assert.False((await accountService.ResetPasswordAsync(user.Email!, resetToken, "third-password", CancellationToken.None)).Succeeded);
        Assert.True(await accountService.CheckPasswordAsync(user.Id, "another-password", CancellationToken.None));
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}