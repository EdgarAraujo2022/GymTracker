using Microsoft.Extensions.DependencyInjection;
using WorkoutTracker.Application.Features.Authentication;
using WorkoutTracker.Application.Features.Exercises;
using WorkoutTracker.Application.Features.MuscleGroups;
using WorkoutTracker.Application.Features.WorkoutGroups;
using WorkoutTracker.Application.Features.Workouts;
using WorkoutTracker.Application.Features.WorkoutExecution;
using WorkoutTracker.Application.Features.Home;
using WorkoutTracker.Application.Features.Cardio;
using WorkoutTracker.Application.Features.BodyMeasurements;

namespace WorkoutTracker.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthenticationUseCases, AuthenticationService>();
        services.AddScoped<IWorkoutGroupUseCases, WorkoutGroupService>();
        services.AddScoped<IMuscleGroupUseCases, MuscleGroupService>();
        services.AddScoped<IExerciseUseCases, ExerciseService>();
        services.AddScoped<IWorkoutUseCases, WorkoutService>();
        services.AddScoped<IWorkoutExecutionUseCases, WorkoutExecutionService>();
        services.AddScoped<IHomeUseCases, HomeService>();
        services.AddScoped<ICardioUseCases, CardioService>();
        services.AddScoped<IBodyMeasurementUseCases, BodyMeasurementService>();
        return services;
    }
}