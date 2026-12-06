using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OpenDirectory.Application.Contracts.Api;
using OpenDirectory.Application.Services;

namespace OpenDirectory.Presentation.Api.Controllers;

[ApiController]
[Route("api/v1/support")]
[Authorize]
public sealed class SupportController(ISupportService support) : ControllerBase
{
    [HttpPost("messages")]
    public async Task<ActionResult<SupportMessageSubmittedDto>> Submit(SubmitSupportRequest request, CancellationToken ct) =>
        Ok(await support.SubmitAsync(request, ct));
}
