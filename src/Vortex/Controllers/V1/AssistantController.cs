using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vortex.DTOs.Request;
using Vortex.DTOs.Response;
using Vortex.Interfaces;

namespace Vortex.Controllers;

[ApiController]
[Route(ApiRoutes.V1 + "/assistant")]
[Authorize]
public class AssistantController : ControllerBase
{
    [HttpPost("chat")]
    public async Task<IActionResult> Chat(
        [FromBody]    AssistantChatRequest  request,
        [FromServices] IAssistantService   service)
    {
        var userId = Guid.Parse(User.FindFirst("user_id")!.Value);
        var result = await service.ChatAsync(userId, request.Message);
        return Ok(ApiResponse<AssistantChatResponse>.Ok(result));
    }
}
