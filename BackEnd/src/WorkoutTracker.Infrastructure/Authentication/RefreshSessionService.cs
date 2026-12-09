using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Authentication;
using WorkoutTracker.Infrastructure.Persistence;

namespace WorkoutTracker.Infrastructure.Authentication;

public sealed class RefreshSessionService(
    WorkoutTrackerDbContext dbContext,
    IClock clock,
    IOptions<SessionOptions> options,
    AuthenticationPolicy authenticationPolicy) : IRefreshSessionService
{
    private readonly SessionOptions _options = options.Value;

    public async Task<RefreshSessionGrant> CreateAsync(
        Guid userId,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var absoluteExpiresAt = now.AddDays(_options.AbsoluteLifetimeDays);
        var idleExpiresAt = Min(now.AddMinutes(_options.IdleTimeoutMinutes), absoluteExpiresAt);
        var session = new RefreshSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAt = now,
            LastActivityAt = now,
            IdleExpiresAt = idleExpiresAt,
            AbsoluteExpiresAt = absoluteExpiresAt,
            UserAgent = Limit(userAgent, 512),
            IpAddress = Limit(ipAddress, 64),
            Version = Guid.NewGuid()
        };
        var rawToken = CreateToken();
        session.Tokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(),
            TokenHash = Hash(rawToken),
            CreatedAt = now,
            Version = Guid.NewGuid()
        });

        dbContext.RefreshSessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToGrant(session, rawToken);
    }

    public async Task<RefreshSessionGrant?> RotateAsync(
        string refreshToken,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var tokenRecord = await dbContext.RefreshTokens
            .Include(token => token.Session)
            .SingleOrDefaultAsync(token => token.TokenHash == Hash(refreshToken), cancellationToken);

        if (tokenRecord is null)
        {
            return null;
        }

        var now = clock.UtcNow;
        var session = tokenRecord.Session;
        if (tokenRecord.UsedAt is not null)
        {
            Revoke(session, now);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        var activeUser = await dbContext.Users.AnyAsync(
            user => user.Id == session.UserId && user.IsActive && (user.EmailConfirmed || authenticationPolicy.AllowUnverifiedEmail),
            cancellationToken);
        if (tokenRecord.RevokedAt is not null
            || session.RevokedAt is not null
            || session.IdleExpiresAt <= now
            || session.AbsoluteExpiresAt <= now
            || !activeUser)
        {
            Revoke(session, now);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        var nextRawToken = CreateToken();
        var nextToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            SessionId = session.Id,
            TokenHash = Hash(nextRawToken),
            CreatedAt = now,
            Version = Guid.NewGuid()
        };
        tokenRecord.UsedAt = now;
        tokenRecord.ReplacedByTokenId = nextToken.Id;
        tokenRecord.Version = Guid.NewGuid();
        session.LastActivityAt = now;
        session.IdleExpiresAt = Min(now.AddMinutes(_options.IdleTimeoutMinutes), session.AbsoluteExpiresAt);
        session.UserAgent = Limit(userAgent, 512);
        session.IpAddress = Limit(ipAddress, 64);
        session.Version = Guid.NewGuid();
        dbContext.RefreshTokens.Add(nextToken);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return null;
        }

        return ToGrant(session, nextRawToken);
    }

    public async Task RevokeAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var token = await dbContext.RefreshTokens
            .Include(record => record.Session)
            .SingleOrDefaultAsync(record => record.TokenHash == Hash(refreshToken), cancellationToken);
        if (token is null)
        {
            return;
        }

        Revoke(token.Session, clock.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeSessionAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await dbContext.RefreshSessions.SingleOrDefaultAsync(item => item.Id == sessionId, cancellationToken);
        if (session is null)
        {
            return;
        }

        Revoke(session, clock.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeAllAsync(Guid userId, Guid? exceptSessionId, CancellationToken cancellationToken)
    {
        var sessions = await dbContext.RefreshSessions
            .Where(session => session.UserId == userId
                && session.RevokedAt == null
                && (exceptSessionId == null || session.Id != exceptSessionId))
            .ToListAsync(cancellationToken);
        var now = clock.UtcNow;
        foreach (var session in sessions)
        {
            Revoke(session, now);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> TouchAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        var session = await dbContext.RefreshSessions
            .Include(item => item.User)
            .SingleOrDefaultAsync(item => item.Id == sessionId, cancellationToken);
        if (session is null)
        {
            return false;
        }

        var now = clock.UtcNow;
        if (session.RevokedAt is not null
            || session.IdleExpiresAt <= now
            || session.AbsoluteExpiresAt <= now
            || !session.User.IsActive
            || (!session.User.EmailConfirmed && !authenticationPolicy.AllowUnverifiedEmail))
        {
            Revoke(session, now);
            await dbContext.SaveChangesAsync(cancellationToken);
            return false;
        }

        session.LastActivityAt = now;
        session.IdleExpiresAt = Min(now.AddMinutes(_options.IdleTimeoutMinutes), session.AbsoluteExpiresAt);
        session.Version = Guid.NewGuid();
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            dbContext.ChangeTracker.Clear();
            return await dbContext.RefreshSessions.AsNoTracking().AnyAsync(
                item => item.Id == sessionId
                    && item.RevokedAt == null
                    && item.IdleExpiresAt > clock.UtcNow
                    && item.AbsoluteExpiresAt > clock.UtcNow
                    && item.User.IsActive
                    && (item.User.EmailConfirmed || authenticationPolicy.AllowUnverifiedEmail),
                cancellationToken);
        }
    }

    private static void Revoke(RefreshSession session, DateTimeOffset now)
    {
        session.RevokedAt ??= now;
        session.Version = Guid.NewGuid();
    }

    private static RefreshSessionGrant ToGrant(RefreshSession session, string rawToken) => new(
        session.UserId,
        session.Id,
        rawToken,
        session.IdleExpiresAt,
        session.AbsoluteExpiresAt);

    private static string CreateToken() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(64));

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static DateTimeOffset Min(DateTimeOffset first, DateTimeOffset second) => first < second ? first : second;

    private static string? Limit(string? value, int maximumLength) =>
        string.IsNullOrWhiteSpace(value) ? null : value[..Math.Min(value.Length, maximumLength)];
}