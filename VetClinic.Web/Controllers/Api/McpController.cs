using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinic.Web.Mcp;

namespace VetClinic.Web.Controllers.Api;

[ApiController]
[Route("mcp")]
public class McpController : ControllerBase
{
    private readonly IMcpServerService _mcpServer;

    public McpController(IMcpServerService mcpServer)
    {
        _mcpServer = mcpServer;
    }

    [HttpGet("info")]
    [AllowAnonymous]
    public IActionResult Info()
    {
        var tools = _mcpServer.GetToolDefinitions();
        return Ok(new
        {
            server = "vetclinic-mcp-server",
            protocol = "Model Context Protocol (JSON-RPC 2.0 Streamable HTTP)",
            protocolVersion = "2025-03-26",
            endpoint = "/mcp",
            authentication = "ASP.NET Core Identity Cookie veya Authorization: Bearer <JWT>",
            toolCount = tools.Count,
            tools = tools.Select(t => new { t.Name, t.Description })
        });
    }

    [HttpPost]
    [Authorize(AuthenticationSchemes = ApiAuthConstants.CookieOrJwt)]
    public async Task<IActionResult> Handle([FromBody] JsonRpcRequest request)
    {
        if (request.Method == "notifications/initialized")
            return Accepted();

        var response = await _mcpServer.HandleAsync(request, User);
        return Ok(response);
    }
}