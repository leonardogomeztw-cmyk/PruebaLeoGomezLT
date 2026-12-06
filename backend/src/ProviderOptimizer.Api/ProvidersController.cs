using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProviderOptimizer.Application;
using ProviderOptimizer.Domain;

namespace ProviderOptimizer.Api;

/// <summary>
/// Endpoints REST de proveedores y optimización.
/// </summary>
[ApiController]
[Route("")]
public sealed class ProvidersController(IOptimizationService optimizer, IProviderRepository repository) : ControllerBase
{
    /// <response code="200">OK.</response>
    /// <response code="400">Entrada inválida.</response>
    /// <response code="409">Sin proveedores ,proveedor(reintentar).</response>
    [HttpPost("optimize")]
    [ProducesResponseType(typeof(OptimizeResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Optimize([FromBody] OptimizeRequest request, CancellationToken ct)
    {
        try
        {
            return Ok(await optimizer.OptimizeAsync(request, ct));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            // "Sin elegibles" o "ya no está disponible"
            return Conflict(new { error = ex.Message });
        }
        catch (DbUpdateConcurrencyException)
        {
            // Otra petición reservó al mismo proveedor al mismo tiempo
            return Conflict(new { error = "Provider availability changed. Retry the request." });
        }
    }

    /// <summary>Registra un proveedor nuevo</summary>
    [HttpPost("providers")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateProviderRequest request, CancellationToken ct)
    {
        try
        {
            var provider = new Provider(Guid.NewGuid(), request.Name, request.AssistanceTypes ?? [],
                request.IsActive, request.IsAvailable, request.Latitude, request.Longitude, request.Rating, request.Capacity);

            await repository.AddAsync(provider, ct);

            return Created($"/providers/{provider.Id}",
                new { provider.Id, provider.Name, provider.AssistanceTypes, provider.Capacity });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (DuplicateProviderException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    /// <summary>Lista los proveedores activos, disponibles y con cupo.</summary>
    [HttpGet("providers/available")]
    [ProducesResponseType(typeof(IEnumerable<AvailableProviderDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Available(CancellationToken ct)
    {
        var providers = await repository.GetAvailableAsync(ct);

        return Ok(providers.Select(p => new AvailableProviderDto(
            p.Id, p.Name, p.AssistanceTypes, p.Latitude, p.Longitude, p.Rating, p.Capacity)));
    }
}

/// <summary>Cuerpo de POST /providers.</summary>
public sealed record CreateProviderRequest(
    string Name, string[]? AssistanceTypes, bool IsActive, bool IsAvailable,
    double Latitude, double Longitude, double Rating, int Capacity);
