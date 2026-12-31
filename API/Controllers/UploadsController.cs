using Business.DTOs;
using Business.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;

/// <summary>
/// Tarif görselleri için güvenli dosya yükleme denetleyicisi.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class UploadsController : ControllerBase
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly Dictionary<string, string> AllowedExtensionsAndMime = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp"
    };

    private readonly IWebHostEnvironment _environment;

    public UploadsController(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    [HttpPost("image")]
    [Authorize]
    [RequestSizeLimit(MaxFileSizeBytes + 131_072)]
    [ProducesResponseType(typeof(ImageUploadResultDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorDto), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ImageUploadResultDto>> UploadImage(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            throw new BadRequestException("Lütfen yüklenecek bir görsel dosyası seçin.");
        }

        if (file.Length > MaxFileSizeBytes)
        {
            throw new BadRequestException("Görsel boyutu en fazla 5 MB olabilir.");
        }

        var extension = Path.GetExtension(file.FileName ?? string.Empty).ToLowerInvariant();
        if (!AllowedExtensionsAndMime.TryGetValue(extension, out var expectedMime))
        {
            throw new BadRequestException("Yalnızca JPG, JPEG, PNG veya WEBP görselleri yüklenebilir.");
        }

        var normalizedContentType = (file.ContentType ?? string.Empty).Trim().ToLowerInvariant();
        if (normalizedContentType != expectedMime &&
            !(extension is ".jpg" or ".jpeg" && normalizedContentType == "image/pjpeg"))
        {
            throw new BadRequestException("Seçilen dosyanın içerik türü geçerli bir görsel değil.");
        }

        await using var inputStream = file.OpenReadStream();
        var header = new byte[12];
        var read = await inputStream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        if (!HasValidImageSignature(extension, header, read))
        {
            throw new BadRequestException("Dosya içeriği seçilen görsel formatıyla eşleşmiyor.");
        }

        inputStream.Position = 0;

        var frontendRoot = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "..", "Frontend"));
        var uploadsDir = Path.Combine(frontendRoot, "assets", "uploads");
        Directory.CreateDirectory(uploadsDir);

        var safeFileName = $"{Guid.NewGuid():N}{extension}";
        var destinationPath = Path.Combine(uploadsDir, safeFileName);

        await using (var outputStream = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await inputStream.CopyToAsync(outputStream, ct);
        }

        var result = new ImageUploadResultDto
        {
            Url = $"/assets/uploads/{safeFileName}",
            FileName = safeFileName,
            SizeBytes = file.Length
        };

        return StatusCode(StatusCodes.Status201Created, result);
    }

    private static bool HasValidImageSignature(string extension, byte[] header, int bytesRead)
    {
        if (extension is ".jpg" or ".jpeg")
        {
            return bytesRead >= 3 &&
                   header[0] == 0xFF &&
                   header[1] == 0xD8 &&
                   header[2] == 0xFF;
        }

        if (extension == ".png")
        {
            return bytesRead >= 8 &&
                   header[0] == 0x89 &&
                   header[1] == 0x50 &&
                   header[2] == 0x4E &&
                   header[3] == 0x47 &&
                   header[4] == 0x0D &&
                   header[5] == 0x0A &&
                   header[6] == 0x1A &&
                   header[7] == 0x0A;
        }

        if (extension == ".webp")
        {
            return bytesRead >= 12 &&
                   header[0] == (byte)'R' &&
                   header[1] == (byte)'I' &&
                   header[2] == (byte)'F' &&
                   header[3] == (byte)'F' &&
                   header[8] == (byte)'W' &&
                   header[9] == (byte)'E' &&
                   header[10] == (byte)'B' &&
                   header[11] == (byte)'P';
        }

        return false;
    }
}
