using Microsoft.AspNetCore.Mvc;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Services;

namespace OpenDirectory.Presentation.Api.Controllers;

[ApiController]
[Route("api/v1/banners")]
public sealed class BannersController(IBannerService banners) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BannerDto>>> Get(CancellationToken ct) =>
        Ok(await banners.GetActiveAsync(ct));
}
