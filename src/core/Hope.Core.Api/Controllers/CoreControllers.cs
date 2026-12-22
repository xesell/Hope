using Hope.Core.Api.Contracts;
using Hope.Core.Api.Domain;
using Hope.Core.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hope.Core.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/pets")]
public sealed class PetsController(PetService pets) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PetListItemResponse>>> List(
        [FromQuery] string? species,
        [FromQuery] string? sex,
        [FromQuery] string? ageGroup,
        [FromQuery] string? size,
        [FromQuery] string? status,
        [FromQuery] string? coatColor,
        CancellationToken cancellationToken)
    {
        if (!TryQuery(species, sex, ageGroup, size, status, coatColor, out var query, out var errors))
        {
            return ValidationProblem(new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Проверьте фильтры"
            });
        }

        return Ok(await pets.SearchAsync(query, includeArchived: false, cancellationToken));
    }

    [HttpGet("found")]
    public async Task<ActionResult<IReadOnlyList<PetListItemResponse>>> Found(CancellationToken cancellationToken) =>
        Ok(await pets.SearchAsync(new PetQuery(null, null, null, null, null, null), includeArchived: true, cancellationToken, archivedOnly: true));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) =>
        (await pets.GetAsync(id, includeArchived: false, cancellationToken)).ToResult();

    private static bool TryQuery(
        string? species,
        string? sex,
        string? ageGroup,
        string? size,
        string? status,
        string? coatColor,
        out PetQuery query,
        out Dictionary<string, string[]> errors)
    {
        errors = [];
        PetSpecies? speciesValue = null;
        PetSex? sexValue = null;
        PetAgeGroup? ageValue = null;
        PetSize? sizeValue = null;
        PetStatus? statusValue = null;
        PetCoatColor? coatValue = null;

        if (!string.IsNullOrWhiteSpace(species))
        {
            if (!CatalogText.TrySpecies(species, out var parsed))
            {
                errors["species"] = ["Неизвестный вид."];
            }
            else
            {
                speciesValue = parsed;
            }
        }

        if (!string.IsNullOrWhiteSpace(sex))
        {
            if (!CatalogText.TrySex(sex, out var parsed))
            {
                errors["sex"] = ["Неизвестный пол."];
            }
            else
            {
                sexValue = parsed;
            }
        }

        if (!string.IsNullOrWhiteSpace(ageGroup))
        {
            if (!CatalogText.TryAgeGroup(ageGroup, out var parsed))
            {
                errors["ageGroup"] = ["Неизвестный возраст."];
            }
            else
            {
                ageValue = parsed;
            }
        }

        if (!string.IsNullOrWhiteSpace(size))
        {
            if (!CatalogText.TrySize(size, out var parsed))
            {
                errors["size"] = ["Неизвестный размер."];
            }
            else
            {
                sizeValue = parsed;
            }
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!CatalogText.TryStatus(status, out var parsed))
            {
                errors["status"] = ["Неизвестный статус."];
            }
            else
            {
                statusValue = parsed;
            }
        }

        if (!string.IsNullOrWhiteSpace(coatColor))
        {
            if (!CatalogText.TryCoatColor(coatColor, out var parsed) || parsed == PetCoatColor.Unknown)
            {
                errors["coatColor"] = ["Неизвестный окрас."];
            }
            else
            {
                coatValue = parsed;
            }
        }

        query = new PetQuery(speciesValue, sexValue, ageValue, sizeValue, statusValue, coatValue);
        return errors.Count == 0;
    }
}

[ApiController]
[AllowAnonymous]
[Route("api/v1/shelter")]
public sealed class ShelterController(ShelterService shelter) : ControllerBase
{
    [HttpGet]
    public async Task<ShelterResponse> Get(CancellationToken cancellationToken) =>
        await shelter.GetAsync(activeNeedsOnly: true, cancellationToken);
}

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/v1/admin/pets")]
public sealed class AdminPetsController(PetService pets) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<PetListItemResponse>> List(CancellationToken cancellationToken) =>
        await pets.SearchAsync(new PetQuery(null, null, null, null, null, null), includeArchived: true, cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) =>
        (await pets.GetAsync(id, includeArchived: true, cancellationToken)).ToResult();

    [HttpPost]
    public async Task<IActionResult> Create(PetWrite request, CancellationToken cancellationToken)
    {
        var result = await pets.CreateAsync(request, cancellationToken);
        var path = result.Body is null ? "/api/v1/admin/pets" : $"/api/v1/pets/{result.Body.Id}";
        return result.ToResult(path);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, PetWrite request, CancellationToken cancellationToken) =>
        (await pets.UpdateAsync(id, request, cancellationToken)).ToResult();

    [HttpPost("{id:guid}/archive")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken) =>
        (await pets.SetArchivedAsync(id, true, cancellationToken)).ToResult();

    [HttpPost("{id:guid}/restore")]
    public async Task<IActionResult> Restore(Guid id, CancellationToken cancellationToken) =>
        (await pets.SetArchivedAsync(id, false, cancellationToken)).ToResult();

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        (await pets.DeleteAsync(id, cancellationToken)).ToResult();

    [HttpPut("{id:guid}/photos")]
    public async Task<IActionResult> Photos(
        Guid id,
        List<PhotoRefWrite>? photos,
        CancellationToken cancellationToken) =>
        (await pets.SetPhotosAsync(id, photos, cancellationToken)).ToResult();
}

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/v1/admin/shelter")]
public sealed class AdminShelterController(ShelterService shelter) : ControllerBase
{
    [HttpGet]
    public async Task<ShelterResponse> Get(CancellationToken cancellationToken) =>
        await shelter.GetAsync(activeNeedsOnly: false, cancellationToken);

    [HttpPut]
    public async Task<IActionResult> Update(ShelterWrite request, CancellationToken cancellationToken) =>
        (await shelter.UpdateAsync(request, cancellationToken)).ToResult();
}
