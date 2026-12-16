using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Application.Features.BodyMeasurements;
using WorkoutTracker.Domain.Entities;

namespace WorkoutTracker.Api.Controllers;

/// <summary>Peso em quilogramas e medidas em centímetros; ao menos um valor deve ser informado.</summary>
public sealed record BodyMeasurementRequest
{
    [Required]
    public DateOnly? MeasuredOn { get; init; }
    public decimal? WeightKg { get; init; }
    public decimal? NeckCm { get; init; }
    public decimal? ChestCm { get; init; }
    public decimal? AbdomenCm { get; init; }
    public decimal? HipsCm { get; init; }
    public decimal? ThighCm { get; init; }
    public decimal? BicepsCm { get; init; }
    public decimal? CalfCm { get; init; }
    /// <summary>Exame de bioimpedância da mesma data; exige o peso. Omitido na edição, remove o exame.</summary>
    public BodyCompositionData? Composition { get; init; }

    internal BodyMeasurementValues ToValues() =>
        new(WeightKg, NeckCm, ChestCm, AbdomenCm, HipsCm, ThighCm, BicepsCm, CalfCm, Composition?.ToDomain());
}

[ApiController]
[Authorize]
[Route("api/body-measurements")]
public sealed class BodyMeasurementsController(IBodyMeasurementUseCases measurements) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<BodyMeasurementResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        Ok(await measurements.ListAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(BodyMeasurementResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(int id, CancellationToken cancellationToken)
    {
        var measurement = await measurements.GetAsync(id, cancellationToken);
        return measurement is null ? Failure(BodyMeasurementStatus.NotFound) : Ok(measurement);
    }

    [HttpPost]
    [ProducesResponseType(typeof(BodyMeasurementResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(BodyMeasurementRequest request, CancellationToken cancellationToken)
    {
        var result = await measurements.CreateAsync(request.MeasuredOn!.Value, request.ToValues(), cancellationToken);
        return result.Status == BodyMeasurementStatus.Success
            ? CreatedAtAction(nameof(Get), new { id = result.Measurement!.Id }, result.Measurement)
            : Failure(result.Status);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(BodyMeasurementResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, BodyMeasurementRequest request, CancellationToken cancellationToken)
    {
        var result = await measurements.UpdateAsync(id, request.MeasuredOn!.Value, request.ToValues(), cancellationToken);
        return result.Status == BodyMeasurementStatus.Success ? Ok(result.Measurement) : Failure(result.Status);
    }

    private ObjectResult Failure(BodyMeasurementStatus status) => status switch
    {
        BodyMeasurementStatus.NotFound => Problem(statusCode: 404, title: "Registro de medidas não encontrado."),
        BodyMeasurementStatus.DuplicateDate => Problem(statusCode: 409, title: "Já existe um registro de medidas nesta data. Edite o registro existente."),
        BodyMeasurementStatus.InvalidDate => Problem(statusCode: 400, title: "Informe uma data válida, que não esteja no futuro."),
        _ => Problem(statusCode: 400, title: "Informe ao menos uma medida, entre 0,01 e 999,99, com até duas casas decimais. Um exame exige o peso e ao menos um dado válido.")
    };
}
