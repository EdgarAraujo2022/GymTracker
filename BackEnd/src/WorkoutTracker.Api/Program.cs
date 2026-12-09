using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using WorkoutTracker.Api.Configuration;
using WorkoutTracker.Api.HealthChecks;
using WorkoutTracker.Api.Middleware;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Application;
using WorkoutTracker.Application.Abstractions;
using WorkoutTracker.Infrastructure;
using WorkoutTracker.Infrastructure.Authentication;
using WorkoutTracker.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment.IsDevelopment());
builder.Services.AddScoped<ICurrentUser, ApiCurrentUser>();
builder.Services.AddScoped<IExerciseImageService, ExerciseImageService>();
builder.Services.AddSingleton<ILegalPolicy>(new ConfiguredLegalPolicy(builder.Configuration));
builder.Services.AddSingleton<IEmailLinkBuilder>(new FrontendEmailLinkBuilder(builder.Configuration));

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));

builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.Issuer)
        && !string.IsNullOrWhiteSpace(options.Audience)
        && options.AccessTokenMinutes is >= 10 and <= 15
        && HasStrongSigningKey(options.SigningKey),
        "JWT issuer, audience, 10-15 minute expiration, and a base64 signing key of at least 256 bits are required.")
    .ValidateOnStart();
builder.Services.AddOptions<WorkoutTracker.Infrastructure.Authentication.SessionOptions>()
    .Bind(builder.Configuration.GetSection(WorkoutTracker.Infrastructure.Authentication.SessionOptions.SectionName))
    .Validate(options => options.IdleTimeoutMinutes == 120
        && options.AbsoluteLifetimeDays >= 1
        && !string.IsNullOrWhiteSpace(options.RefreshCookieName),
        "Session idle timeout must remain 120 minutes and an absolute lifetime must be configured.")
    .ValidateOnStart();

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
if (!HasStrongSigningKey(jwtOptions.SigningKey))
{
    throw new InvalidOperationException("Configure uma chave JWT base64 de pelo menos 256 bits em User Secrets ou variável de ambiente.");
}

var signingKey = Convert.FromBase64String(jwtOptions.SigningKey);
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKey),
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "sub"
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("postgresql");
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Workout Tracker API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Access token JWT"
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
    });
});

var app = builder.Build();
app.UseMiddleware<ApiExceptionMiddleware>();
app.UseCors();
app.UseRateLimiter();
app.UseMiddleware<RefreshCookieOriginMiddleware>();
app.UseAuthentication();
app.UseMiddleware<SessionActivityMiddleware>();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapGet("/api/dev/emails", (WorkoutTracker.Infrastructure.Services.DevelopmentEmailOutbox outbox) =>
        Results.Ok(outbox.Messages));
}

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.ToDictionary(entry => entry.Key, entry => entry.Value.Status.ToString())
        });
    }
});
app.MapControllers();

app.Run();

static bool HasStrongSigningKey(string? value)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        return false;
    }

    try
    {
        return Convert.FromBase64String(value).Length >= 32;
    }
    catch (FormatException)
    {
        return false;
    }
}

public partial class Program;
