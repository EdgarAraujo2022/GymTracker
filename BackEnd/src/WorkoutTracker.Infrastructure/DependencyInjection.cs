using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Authentication;
using WorkoutTracker.Application.Features.Exercises;
using WorkoutTracker.Application.Features.MuscleGroups;
using WorkoutTracker.Application.Features.WorkoutGroups;
using WorkoutTracker.Application.Features.Workouts;
using WorkoutTracker.Application.Features.WorkoutExecution;
using WorkoutTracker.Application.Features.Home;
using WorkoutTracker.Application.Features.Cardio;
using WorkoutTracker.Application.Features.BodyMeasurements;
using WorkoutTracker.Infrastructure.Authentication;
using WorkoutTracker.Infrastructure.Identity;
using WorkoutTracker.Infrastructure.Persistence;
using WorkoutTracker.Infrastructure.Services;

namespace WorkoutTracker.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("ConnectionStrings:DefaultConnection must be configured outside source control.");
        }

        services.AddDbContext<WorkoutTrackerDbContext>(options => options.UseNpgsql(
            connectionString,
            postgres => postgres.MigrationsAssembly(typeof(WorkoutTrackerDbContext).Assembly.FullName)));

        var authenticationPolicy = new AuthenticationPolicy(
            configuration.GetValue<bool>("Authentication:AllowUnverifiedEmail"));
        services.AddSingleton(authenticationPolicy);
        services.AddSingleton(new GoogleAuthenticationOptions(configuration["Authentication:Google:ClientId"]));
        services.AddScoped<IGoogleTokenVerifier, GoogleTokenVerifier>();
        services.AddScoped<IGoogleAccountStore, GoogleAccountStore>();
        services.AddScoped<IGoogleAuthentication, GoogleAuthentication>();
        services.AddIdentityCore<WorkoutTrackerUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = !authenticationPolicy.AllowUnverifiedEmail;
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
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<WorkoutTrackerDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        services.Configure<DataProtectionTokenProviderOptions>(options => options.TokenLifespan = TimeSpan.FromHours(24));
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<SessionOptions>(configuration.GetSection(SessionOptions.SectionName));
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<IUserAccountService, IdentityUserAccountService>();
        services.AddScoped<IRefreshSessionService, RefreshSessionService>();
        services.AddScoped<IWorkoutGroupRepository, WorkoutGroupRepository>();
        services.AddScoped<IMuscleGroupRepository, MuscleGroupRepository>();
        services.AddScoped<IExerciseRepository, ExerciseRepository>();
        services.AddScoped<IWorkoutRepository, WorkoutRepository>();
        services.AddScoped<IWorkoutExecutionRepository, WorkoutExecutionRepository>();
        services.AddScoped<IHomeRepository, HomeRepository>();
        services.AddScoped<ICardioRepository, CardioRepository>();
        services.AddScoped<IBodyMeasurementRepository, BodyMeasurementRepository>();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();

        if (isDevelopment)
        {
            services.AddSingleton<DevelopmentEmailOutbox>();
            services.AddSingleton<IEmailSender, DevelopmentEmailSender>();
        }
        else
        {
            services.AddSingleton<IEmailSender, UnavailableEmailSender>();
        }

        return services;
    }
}