using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Domain.Entities;
using WorkoutTracker.Infrastructure.Identity;

namespace WorkoutTracker.Infrastructure.Persistence;

public sealed class WorkoutTrackerDbContext(DbContextOptions<WorkoutTrackerDbContext> options)
    : IdentityDbContext<WorkoutTrackerUser, IdentityRole<Guid>, Guid>(options)
{
    internal const string BodyMeasurementDateIndex = "IX_BodyMeasurements_UserId_MeasuredOn";

    public DbSet<RefreshSession> RefreshSessions => Set<RefreshSession>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<WorkoutGroup> WorkoutGroups => Set<WorkoutGroup>();
    public DbSet<MuscleGroup> MuscleGroups => Set<MuscleGroup>();
    public DbSet<Exercise> Exercises => Set<Exercise>();
    public DbSet<Workout> Workouts => Set<Workout>();
    public DbSet<WorkoutExercise> WorkoutExercises => Set<WorkoutExercise>();
    public DbSet<WorkoutExecution> WorkoutExecutions => Set<WorkoutExecution>();
    public DbSet<WorkoutExecutionExercise> WorkoutExecutionExercises => Set<WorkoutExecutionExercise>();
    public DbSet<WorkoutExecutionSet> WorkoutExecutionSets => Set<WorkoutExecutionSet>();
    public DbSet<CardioExecution> CardioExecutions => Set<CardioExecution>();
    public DbSet<BodyMeasurement> BodyMeasurements => Set<BodyMeasurement>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Exercise>(entity =>
        {
            entity.HasKey(exercise => exercise.Id);
            entity.Property(exercise => exercise.Name).HasMaxLength(100).IsRequired();
            entity.Property(exercise => exercise.Description).HasMaxLength(500);
            entity.HasIndex(exercise => exercise.UserId);
            entity.HasOne<WorkoutTrackerUser>().WithMany().HasForeignKey(exercise => exercise.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(exercise => new { exercise.MuscleGroupId, exercise.IsActive });
            entity.HasOne(exercise => exercise.MuscleGroup).WithMany()
                .HasForeignKey(exercise => exercise.MuscleGroupId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MuscleGroup>(entity =>
        {
            entity.HasKey(group => group.Id);
            entity.Property(group => group.Name).HasMaxLength(100).IsRequired();
            entity.Property(group => group.Description).HasMaxLength(500);
            entity.HasIndex(group => new { group.UserId, group.IsActive });
            entity.HasOne<WorkoutTrackerUser>().WithMany().HasForeignKey(group => group.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<WorkoutGroup>(entity =>
        {
            entity.ToTable("WorkoutGroups", table =>
            {
                table.HasCheckConstraint("CK_WorkoutGroups_CurrentActive", "NOT \"IsCurrent\" OR \"IsActive\"");
                table.HasCheckConstraint("CK_WorkoutGroups_CurrentCycleNumber", "\"CurrentCycleNumber\" > 0");
            });
            entity.HasKey(group => group.Id);
            entity.Property(group => group.Name).HasMaxLength(100).IsRequired();
            entity.Property(group => group.Description).HasMaxLength(500);
            entity.Property(group => group.CurrentCycleNumber).HasDefaultValue(1);
            entity.HasIndex(group => group.UserId);
            entity.HasIndex(group => group.UserId, "IX_WorkoutGroups_UserId_Current").IsUnique()
                .HasFilter("\"IsCurrent\" = TRUE");
            entity.HasOne<WorkoutTrackerUser>().WithMany().HasForeignKey(group => group.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Workout>(entity =>
        {
            entity.ToTable("Workouts", table =>
                table.HasCheckConstraint("CK_Workouts_Order", "\"Order\" > 0"));
            entity.HasKey(workout => workout.Id);
            entity.Property(workout => workout.Name).HasMaxLength(100).IsRequired();
            entity.Property(workout => workout.Description).HasMaxLength(500);
            entity.HasIndex(workout => new { workout.WorkoutGroupId, workout.IsActive, workout.Order });
            entity.HasOne(workout => workout.WorkoutGroup).WithMany()
                .HasForeignKey(workout => workout.WorkoutGroupId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<WorkoutExercise>(entity =>
        {
            entity.ToTable("WorkoutExercises", table =>
            {
                table.HasCheckConstraint("CK_WorkoutExercises_Order", "\"Order\" > 0");
                table.HasCheckConstraint("CK_WorkoutExercises_Sets", "\"Sets\" > 0");
                table.HasCheckConstraint("CK_WorkoutExercises_RestSeconds", "\"RestSeconds\" >= 0");
                table.HasCheckConstraint("CK_WorkoutExercises_SuggestedWeight", "\"SuggestedWeight\" >= 0");
            });
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Repetitions).HasMaxLength(20).IsRequired();
            entity.Property(item => item.Observation).HasMaxLength(500);
            entity.Property(item => item.SuggestedWeight).HasPrecision(18, 2);
            entity.HasIndex(item => new { item.WorkoutId, item.Order }).IsUnique()
                .HasFilter("NOT \"IsRemoved\"");
            entity.HasIndex(item => new { item.WorkoutId, item.ExerciseId }).IsUnique()
                .HasFilter("NOT \"IsRemoved\"");
            entity.HasOne(item => item.Workout).WithMany(workout => workout.Exercises)
                .HasForeignKey(item => item.WorkoutId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.Exercise).WithMany()
                .HasForeignKey(item => item.ExerciseId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<WorkoutExecution>(entity =>
        {
            entity.ToTable("WorkoutExecutions", table =>
                table.HasCheckConstraint(
                    "CK_WorkoutExecutions_StatusFinishedAt",
                    "(\"Status\" = 0 AND \"FinishedAt\" IS NULL) OR (\"Status\" = 1 AND \"FinishedAt\" IS NOT NULL)"));
            entity.HasKey(execution => execution.Id);
            entity.Property(execution => execution.WorkoutNameSnapshot).HasMaxLength(100).IsRequired();
            entity.Property(execution => execution.WorkoutGroupNameSnapshot).HasMaxLength(100).IsRequired();
            entity.Property(execution => execution.Status).IsRequired();
            entity.HasIndex(execution => new { execution.WorkoutId, execution.CycleNumber, execution.Status });
            entity.HasIndex(execution => new { execution.WorkoutId, execution.Status, execution.FinishedAt });
            entity.HasIndex(execution => execution.WorkoutId, "IX_WorkoutExecutions_WorkoutId_InProgress")
                .IsUnique().HasFilter("\"Status\" = 0");
            entity.HasOne(execution => execution.Workout).WithMany()
                .HasForeignKey(execution => execution.WorkoutId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<WorkoutExecutionExercise>(entity =>
        {
            entity.ToTable("WorkoutExecutionExercises", table =>
            {
                table.HasCheckConstraint("CK_WorkoutExecutionExercises_Order", "\"Order\" > 0");
                table.HasCheckConstraint("CK_WorkoutExecutionExercises_PlannedSets", "\"PlannedSets\" > 0");
                table.HasCheckConstraint(
                    "CK_WorkoutExecutionExercises_PlannedRestSeconds", "\"PlannedRestSeconds\" >= 0");
                table.HasCheckConstraint(
                    "CK_WorkoutExecutionExercises_PlannedWeight", "\"PlannedWeight\" >= 0");
            });
            entity.HasKey(item => item.Id);
            entity.Property(item => item.PlannedRepetitions).HasMaxLength(20).IsRequired();
            entity.Property(item => item.PlannedObservation).HasMaxLength(500);
            entity.Property(item => item.PlannedWeight).HasPrecision(18, 2);
            entity.Property(item => item.ExerciseNameSnapshot).HasMaxLength(100).IsRequired();
            entity.Property(item => item.ExerciseDescriptionSnapshot).HasMaxLength(500);
            entity.HasIndex(item => new { item.WorkoutExecutionId, item.Order }).IsUnique();
            entity.HasOne(item => item.WorkoutExecution).WithMany(execution => execution.Exercises)
                .HasForeignKey(item => item.WorkoutExecutionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.Exercise).WithMany()
                .HasForeignKey(item => item.ExerciseId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<WorkoutExecutionSet>(entity =>
        {
            entity.ToTable("WorkoutExecutionSets", table =>
            {
                table.HasCheckConstraint("CK_WorkoutExecutionSets_Number", "\"Number\" > 0");
                table.HasCheckConstraint("CK_WorkoutExecutionSets_Load", "\"Load\" >= 0");
                table.HasCheckConstraint("CK_WorkoutExecutionSets_Repetitions", "\"Repetitions\" > 0");
            });
            entity.HasKey(set => set.Id);
            entity.Property(set => set.Load).HasPrecision(18, 2);
            entity.Property(set => set.Observation).HasMaxLength(500);
            entity.HasIndex(set => new { set.WorkoutExecutionExerciseId, set.Number }).IsUnique();
            entity.HasOne(set => set.WorkoutExecutionExercise).WithMany(item => item.Sets)
                .HasForeignKey(set => set.WorkoutExecutionExerciseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CardioExecution>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.ExerciseName).HasMaxLength(100).IsRequired();
            entity.Property(item => item.ImageReference).HasMaxLength(2048);
            entity.Property(item => item.DistanceKm).HasPrecision(10, 3);
            entity.Property(item => item.Observation).HasMaxLength(500);
            entity.HasIndex(item => item.UserId).IsUnique().HasFilter("\"FinishedAt\" IS NULL");
            entity.HasIndex(item => new { item.UserId, item.FinishedAt });
            entity.HasOne<WorkoutTrackerUser>().WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Exercise>().WithMany().HasForeignKey(item => item.ExerciseId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<BodyMeasurement>(entity =>
        {
            entity.ToTable("BodyMeasurements", table =>
            {
                table.HasCheckConstraint("CK_BodyMeasurements_AnyValue",
                    "num_nonnulls(\"WeightKg\", \"NeckCm\", \"ChestCm\", \"AbdomenCm\", \"HipsCm\", \"ThighCm\", \"BicepsCm\", \"CalfCm\") > 0");
                table.HasCheckConstraint("CK_BodyMeasurements_PositiveValues",
                    "LEAST(\"WeightKg\", \"NeckCm\", \"ChestCm\", \"AbdomenCm\", \"HipsCm\", \"ThighCm\", \"BicepsCm\", \"CalfCm\") > 0");
                table.HasCheckConstraint("CK_BodyMeasurements_ExamWeight", "\"ExamType\" IS NULL OR \"WeightKg\" IS NOT NULL");
            });
            entity.HasKey(item => item.Id);
            entity.Property(item => item.WeightKg).HasPrecision(5, 2);
            entity.Property(item => item.NeckCm).HasPrecision(5, 2);
            entity.Property(item => item.ChestCm).HasPrecision(5, 2);
            entity.Property(item => item.AbdomenCm).HasPrecision(5, 2);
            entity.Property(item => item.HipsCm).HasPrecision(5, 2);
            entity.Property(item => item.ThighCm).HasPrecision(5, 2);
            entity.Property(item => item.BicepsCm).HasPrecision(5, 2);
            entity.Property(item => item.CalfCm).HasPrecision(5, 2);
            entity.OwnsOne(item => item.Composition, composition =>
            {
                composition.Property(item => item.ExamType).HasConversion<string>().HasMaxLength(40).HasColumnName("ExamType");
                composition.Property(item => item.SkeletalMuscleKg).HasPrecision(5, 2).HasColumnName("SkeletalMuscleKg");
                composition.Property(item => item.BodyFatKg).HasPrecision(5, 2).HasColumnName("BodyFatKg");
                composition.Property(item => item.BodyFatPercent).HasPrecision(5, 2).HasColumnName("BodyFatPercent");
                composition.Property(item => item.VisceralFatLevel).HasColumnName("VisceralFatLevel");
                composition.Property(item => item.BodyWaterL).HasPrecision(5, 2).HasColumnName("BodyWaterL");
                composition.Property(item => item.BasalMetabolicRateKcal).HasColumnName("BasalMetabolicRateKcal");
                composition.Property(item => item.Score).HasColumnName("ExamScore");
                composition.Property(item => item.LeanRightArmKg).HasPrecision(5, 2).HasColumnName("LeanRightArmKg");
                composition.Property(item => item.LeanLeftArmKg).HasPrecision(5, 2).HasColumnName("LeanLeftArmKg");
                composition.Property(item => item.LeanTrunkKg).HasPrecision(5, 2).HasColumnName("LeanTrunkKg");
                composition.Property(item => item.LeanRightLegKg).HasPrecision(5, 2).HasColumnName("LeanRightLegKg");
                composition.Property(item => item.LeanLeftLegKg).HasPrecision(5, 2).HasColumnName("LeanLeftLegKg");
            });
            entity.HasIndex(item => new { item.UserId, item.MeasuredOn }).IsUnique()
                .HasDatabaseName(BodyMeasurementDateIndex);
            entity.HasOne<WorkoutTrackerUser>().WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<WorkoutTrackerUser>(entity =>
        {
            entity.Property(user => user.Name).HasMaxLength(200).IsRequired();
            entity.Property(user => user.TermsVersion).HasMaxLength(64).IsRequired();
            entity.Property(user => user.PrivacyPolicyVersion).HasMaxLength(64).IsRequired();
            entity.HasIndex(user => user.NormalizedEmail).IsUnique();
        });

        builder.Entity<RefreshSession>(entity =>
        {
            entity.HasKey(session => session.Id);
            entity.Property(session => session.UserAgent).HasMaxLength(512);
            entity.Property(session => session.IpAddress).HasMaxLength(64);
            entity.Property(session => session.Version).IsConcurrencyToken();
            entity.HasIndex(session => new { session.UserId, session.RevokedAt });
            entity.HasOne(session => session.User)
                .WithMany()
                .HasForeignKey(session => session.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(token => token.Id);
            entity.Property(token => token.TokenHash).HasMaxLength(64).IsRequired();
            entity.Property(token => token.Version).IsConcurrencyToken();
            entity.HasIndex(token => token.TokenHash).IsUnique();
            entity.HasOne(token => token.Session)
                .WithMany(session => session.Tokens)
                .HasForeignKey(token => token.SessionId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}