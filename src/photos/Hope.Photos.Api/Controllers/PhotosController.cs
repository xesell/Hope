using Hope.Photos.Api.Data;
using SixLabors.ImageSharp;
using Hope.Photos.Api.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hope.Photos.Api.Controllers;

public sealed class PhotoCreatedResponse
{
    public Guid PhotoId { get; set; }

    public string? Url { get; set; }

    public string? ThumbnailUrl { get; set; }
}

public sealed class PhotoLinkResponse
{
    public Guid PhotoId { get; set; }

    public string? Url { get; set; }

    public string? ThumbnailUrl { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }
}

[ApiController]
[Route("api/v1/photos")]
public sealed class PhotosController(PhotoDbContext db, IPhotoObjectStore store) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var photo = await db.Photos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (photo is null)
        {
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Не найдено" });
        }

        if (!store.IsConfigured)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, NotConfigured());
        }

        return Ok(new PhotoLinkResponse
        {
            PhotoId = photo.Id,
            Url = store.PresignGet(photo.ObjectKey),
            ThumbnailUrl = store.PresignGet(photo.ThumbKey),
            ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(15)
        });
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}/file")]
    public Task<IActionResult> File(Guid id, CancellationToken cancellationToken) =>
        ServeAsync(id, thumb: false, cancellationToken);

    [AllowAnonymous]
    [HttpGet("{id:guid}/thumb")]
    public Task<IActionResult> Thumb(Guid id, CancellationToken cancellationToken) =>
        ServeAsync(id, thumb: true, cancellationToken);

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken cancellationToken)
    {
        if (!store.IsConfigured)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, NotConfigured());
        }

        if (file is null || file.Length <= 0)
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["file"] = ["Выберите файл изображения."]
            })
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Проверьте поля"
            });
        }

        if (!PetImageEncoder.IsAllowed(file.ContentType))
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["file"] = ["Допустимы JPEG, PNG и WebP."]
            })
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Проверьте поля"
            });
        }

        StoredImage encoded;
        try
        {
            await using var input = file.OpenReadStream();
            encoded = await PetImageEncoder.EncodeAsync(input, cancellationToken);
        }
        catch (UnknownImageFormatException)
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["file"] = ["Файл не является изображением."]
            })
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Проверьте поля"
            });
        }

        var id = Guid.NewGuid();
        var photo = new PhotoFile
        {
            Id = id,
            ObjectKey = $"pets/{id}/display.jpg",
            ThumbKey = $"pets/{id}/thumb.jpg",
            ContentType = "image/jpeg",
            SizeBytes = encoded.Display.Length,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await store.PutAsync(photo.ObjectKey, encoded.Display, "image/jpeg", cancellationToken);
        await store.PutAsync(photo.ThumbKey, encoded.Thumbnail, "image/jpeg", cancellationToken);
        db.Photos.Add(photo);
        await db.SaveChangesAsync(cancellationToken);

        return Created($"/api/v1/photos/{id}", new PhotoCreatedResponse
        {
            PhotoId = id,
            Url = store.PresignGet(photo.ObjectKey),
            ThumbnailUrl = store.PresignGet(photo.ThumbKey)
        });
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var photo = await db.Photos.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (photo is null)
        {
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Не найдено" });
        }

        if (store.IsConfigured)
        {
            await store.DeleteAsync(photo.ObjectKey, cancellationToken);
            await store.DeleteAsync(photo.ThumbKey, cancellationToken);
        }

        db.Photos.Remove(photo);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<IActionResult> ServeAsync(Guid id, bool thumb, CancellationToken cancellationToken)
    {
        var photo = await db.Photos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (photo is null)
        {
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Не найдено" });
        }

        if (!store.IsConfigured)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, NotConfigured());
        }

        var bytes = await store.GetAsync(thumb ? photo.ThumbKey : photo.ObjectKey, cancellationToken);
        if (bytes is null || bytes.Length == 0)
        {
            return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Не найдено" });
        }

        return File(bytes, photo.ContentType);
    }

    private static ProblemDetails NotConfigured() => new()
    {
        Status = StatusCodes.Status503ServiceUnavailable,
        Title = "Хранилище фотографий не настроено."
    };
}
