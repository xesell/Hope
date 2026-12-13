using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;

namespace Hope.Photos.Api.Storage;

public sealed class S3Options
{
    public const string SectionName = "S3";

    public string ServiceUrl { get; set; } = "";

    public string Bucket { get; set; } = "";

    public string AccessKey { get; set; } = "";

    public string SecretKey { get; set; } = "";

    public string Region { get; set; } = "us-east-1";

    public bool ForcePathStyle { get; set; } = true;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(ServiceUrl)
        && !string.IsNullOrWhiteSpace(Bucket)
        && !string.IsNullOrWhiteSpace(AccessKey)
        && !string.IsNullOrWhiteSpace(SecretKey);
}

public sealed class StoredImage
{
    public byte[] Display { get; init; } = [];

    public byte[] Thumbnail { get; init; } = [];
}

public static class PetImageEncoder
{
    private static readonly string[] Allowed = ["image/jpeg", "image/png", "image/webp"];

    public static bool IsAllowed(string? contentType) =>
        Allowed.Contains((contentType ?? "").Split(';')[0].Trim(), StringComparer.OrdinalIgnoreCase);

    public static async Task<StoredImage> EncodeAsync(Stream source, CancellationToken cancellationToken)
    {
        using var image = await Image.LoadAsync(source, cancellationToken);
        return new StoredImage
        {
            Display = await SaveAsync(image, 1600, 80, cancellationToken),
            Thumbnail = await SaveAsync(image, 480, 75, cancellationToken)
        };
    }

    private static async Task<byte[]> SaveAsync(Image image, int maxEdge, int quality, CancellationToken cancellationToken)
    {
        using var clone = image.Clone(operation => operation.Resize(new ResizeOptions
        {
            Mode = ResizeMode.Max,
            Size = new Size(maxEdge, maxEdge)
        }));
        await using var buffer = new MemoryStream();
        await clone.SaveAsJpegAsync(buffer, new JpegEncoder { Quality = quality }, cancellationToken);
        return buffer.ToArray();
    }
}

public interface IPhotoObjectStore
{
    bool IsConfigured { get; }

    Task PutAsync(string key, byte[] body, string contentType, CancellationToken cancellationToken);

    Task DeleteAsync(string key, CancellationToken cancellationToken);

    string? PresignGet(string key);
}

public sealed class S3PhotoObjectStore : IPhotoObjectStore, IDisposable
{
    private readonly S3Options _options;
    private readonly IAmazonS3? _client;

    public S3PhotoObjectStore(IConfiguration configuration)
    {
        _options = configuration.GetSection(S3Options.SectionName).Get<S3Options>() ?? new S3Options();
        if (!_options.IsConfigured)
        {
            return;
        }

        var region = string.IsNullOrWhiteSpace(_options.Region) ? "us-east-1" : _options.Region.Trim();
        _client = new AmazonS3Client(
            _options.AccessKey.Trim(),
            _options.SecretKey.Trim(),
            new AmazonS3Config
            {
                ServiceURL = _options.ServiceUrl.Trim(),
                ForcePathStyle = _options.ForcePathStyle,
                AuthenticationRegion = region,
                RegionEndpoint = RegionEndpoint.GetBySystemName(region)
            });
    }

    public bool IsConfigured => _client is not null;

    public async Task PutAsync(string key, byte[] body, string contentType, CancellationToken cancellationToken)
    {
        if (_client is null)
        {
            throw new InvalidOperationException("S3 is not configured.");
        }

        await _client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _options.Bucket.Trim(),
            Key = key,
            InputStream = new MemoryStream(body),
            ContentType = contentType
        }, cancellationToken);
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        if (_client is null)
        {
            throw new InvalidOperationException("S3 is not configured.");
        }

        await _client.DeleteObjectAsync(_options.Bucket.Trim(), key, cancellationToken);
    }

    public string? PresignGet(string key)
    {
        if (_client is null)
        {
            return null;
        }

        return _client.GetPreSignedURL(new GetPreSignedUrlRequest
        {
            BucketName = _options.Bucket.Trim(),
            Key = key,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.AddMinutes(15)
        });
    }

    public void Dispose() => _client?.Dispose();
}

public sealed class MemoryPhotoObjectStore : IPhotoObjectStore
{
    private readonly Dictionary<string, byte[]> _objects = new(StringComparer.Ordinal);

    public bool IsConfigured => true;

    public Task PutAsync(string key, byte[] body, string contentType, CancellationToken cancellationToken)
    {
        _objects[key] = body;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        _objects.Remove(key);
        return Task.CompletedTask;
    }

    public string? PresignGet(string key) => _objects.ContainsKey(key) ? $"memory://{key}" : null;
}
