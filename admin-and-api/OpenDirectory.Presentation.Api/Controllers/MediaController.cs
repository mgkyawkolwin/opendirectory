using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenDirectory.Application.Abstractions;
using OpenDirectory.Application.Contracts.Api;

namespace OpenDirectory.Presentation.Api.Controllers;

public sealed class MediaUploadForm
{
    public BusinessMediaKind Kind { get; set; }
    public IFormFile? File { get; set; }
}

/// <summary>Image / document uploads for signed-in users (business photos, avatar, ID and claim documents).</summary>
[ApiController]
[Route("api/v1/media")]
[Authorize]
public sealed class MediaController(IBusinessMediaStorage mediaStorage) : ControllerBase
{
    private const long MaxBytes = 5 * 1024 * 1024;

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxBytes + 64 * 1024)]
    public async Task<ActionResult<BusinessMediaUploadResponse>> Upload([FromForm] MediaUploadForm form, CancellationToken ct)
    {
        var file = form.File;
        if (file is null || file.Length == 0)
            return Invalid("Please choose a file.");
        if (file.Length > MaxBytes)
            return Invalid($"File size cannot exceed {MaxBytes / (1024 * 1024)} MB.");

        // Claim proof may also be a PDF; everything else must be an image.
        var isImage = file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase);
        var isPdf = file.ContentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase);
        if (!isImage && !(isPdf && form.Kind == BusinessMediaKind.ClaimDocument))
            return Invalid(form.Kind == BusinessMediaKind.ClaimDocument ? "Only images and PDF files are allowed." : "Only image files are allowed.");

        try
        {
            await using var stream = file.OpenReadStream();
            var uploaded = await mediaStorage.UploadImageAsync(form.Kind, stream, file.ContentType, file.FileName, ct);
            return Ok(new BusinessMediaUploadResponse(uploaded.ObjectName, uploaded.SignedUrl));
        }
        catch (InvalidOperationException ex)
        {
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: ex.Message);
        }
    }

    private ActionResult Invalid(string message) =>
        ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["file"] = [message] }));
}
