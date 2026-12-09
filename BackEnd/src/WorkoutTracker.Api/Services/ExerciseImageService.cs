using ImageMagick;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Application.Features.Exercises;

namespace WorkoutTracker.Api.Services;

public interface IExerciseImageService
{
    Task<(ExerciseResponse? Exercise, bool Invalid)> SaveAsync(int exerciseId, IFormFile file, CancellationToken cancellationToken);
    Task<(Stream Stream, string ContentType)?> OpenAsync(int exerciseId, Guid version, string extension, CancellationToken cancellationToken);
    Task<ExerciseResponse?> RemoveAsync(int exerciseId, CancellationToken cancellationToken);
}

public sealed class ExerciseImageService(
    IExerciseUseCases exercises,
    ICurrentUser currentUser,
    IWebHostEnvironment environment,
    IConfiguration configuration,
    ILogger<ExerciseImageService> logger) : IExerciseImageService
{
    private const long MaxBytes = 10 * 1024 * 1024;
    private const long MaxPixels = 100_000_000;
    private string Root => configuration["ExerciseImages:Path"] is { Length: > 0 } path
        ? Path.GetFullPath(path)
        : Path.Combine(environment.ContentRootPath, "storage", "exercise-images");
    private Guid UserId => currentUser.UserId is { } id && id != Guid.Empty
        ? id : throw new InvalidOperationException("Usuário autenticado inválido.");

    public async Task<(ExerciseResponse? Exercise, bool Invalid)> SaveAsync(
        int exerciseId, IFormFile file, CancellationToken cancellationToken)
    {
        var exercise = await exercises.GetAsync(exerciseId, cancellationToken);
        if (exercise is null || exercise.IsDefault) return (null, false);
        if (file.Length is <= 0 or > MaxBytes) return (null, true);

        await using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);
        if (buffer.Length is <= 0 or > MaxBytes) return (null, true);
        buffer.Position = 0;
        var signature = buffer.GetBuffer().AsSpan(0, (int)buffer.Length);
        var extension = signature.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }) ? "png"
            : signature.StartsWith(new byte[] { 0xff, 0xd8, 0xff }) ? "jpg" : "";
        if (extension.Length == 0) return (null, true);
        try
        {
            var settings = new MagickReadSettings { Format = extension == "png" ? MagickFormat.Png : MagickFormat.Jpeg };
            using var image = new MagickImage();
            image.Ping(buffer, settings);
            if ((long)image.Width * image.Height > MaxPixels) return (null, true);
            buffer.Position = 0;
            image.Read(buffer, settings);
        }
        catch (MagickException) { return (null, true); }

        var version = Guid.NewGuid();
        var directory = Path.Combine(Root, UserId.ToString("N"), exerciseId.ToString());
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"{version:N}.{extension}");
        buffer.Position = 0;
        await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
            await buffer.CopyToAsync(output, cancellationToken);

        var reference = $"/api/exercises/{exerciseId}/images/{version:N}/{extension}";
        try
        {
            var updated = await exercises.SetImageAsync(exerciseId, reference, cancellationToken);
            if (updated is null)
                logger.LogWarning("A imagem do exercício {ExerciseId} não pôde ser vinculada; o arquivo foi preservado.", exerciseId);
            return (updated, false);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Não foi possível vincular a imagem ao exercício {ExerciseId}; o arquivo foi preservado para recuperação.", exerciseId);
            throw;
        }
    }

    public async Task<(Stream Stream, string ContentType)?> OpenAsync(
        int exerciseId, Guid version, string extension, CancellationToken cancellationToken)
    {
        if (extension is not ("jpg" or "png")) return null;
        var exercise = await exercises.GetAsync(exerciseId, cancellationToken);
        if (exercise is null || exercise.IsDefault) return null;
        var path = Path.Combine(Root, UserId.ToString("N"), exerciseId.ToString(), $"{version:N}.{extension}");
        try
        {
            return (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true),
                extension == "png" ? "image/png" : "image/jpeg");
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public Task<ExerciseResponse?> RemoveAsync(int exerciseId, CancellationToken cancellationToken) =>
        exercises.SetImageAsync(exerciseId, null, cancellationToken);
}
