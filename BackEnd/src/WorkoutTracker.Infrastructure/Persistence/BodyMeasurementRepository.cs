using Microsoft.EntityFrameworkCore;
using Npgsql;
using WorkoutTracker.Application.Features.BodyMeasurements;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Infrastructure.Persistence;

public sealed class BodyMeasurementRepository(WorkoutTrackerDbContext db) : IBodyMeasurementRepository
{
    public async Task<IReadOnlyList<BodyMeasurement>> ListAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.BodyMeasurements.AsNoTracking().Where(item => item.UserId == userId)
            .OrderByDescending(item => item.MeasuredOn).ToListAsync(cancellationToken);

    public Task<BodyMeasurement?> FindAsync(Guid userId, int id, CancellationToken cancellationToken) =>
        db.BodyMeasurements.SingleOrDefaultAsync(item => item.UserId == userId && item.Id == id, cancellationToken);

    public async Task<decimal?> FindWeightAsync(Guid userId, DateOnly date, CancellationToken cancellationToken)
    {
        var weights = db.BodyMeasurements.Where(item => item.UserId == userId && item.WeightKg != null);
        return await weights.Where(item => item.MeasuredOn <= date).OrderByDescending(item => item.MeasuredOn)
                .Select(item => item.WeightKg).FirstOrDefaultAsync(cancellationToken)
            ?? await weights.Where(item => item.MeasuredOn > date).OrderBy(item => item.MeasuredOn)
                .Select(item => item.WeightKg).FirstOrDefaultAsync(cancellationToken);
    }

    public void Add(BodyMeasurement measurement) => db.BodyMeasurements.Add(measurement);

    public async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: WorkoutTrackerDbContext.BodyMeasurementDateIndex
        })
        {
            return false;
        }
    }
}
