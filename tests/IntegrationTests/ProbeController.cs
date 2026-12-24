using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ServiceDesk.IntegrationTests;

/// <summary>Stands in for an ordinary staff endpoint. It exists only in tests.</summary>
[ApiController]
[Route("test/probe")]
public class ProbeController : ControllerBase
{
    [HttpGet]
    public IActionResult Read() => NoContent();

    [HttpPost, HttpPut, HttpPatch, HttpDelete]
    public IActionResult Change() => NoContent();

    [HttpGet("admin")]
    [Authorize(Roles = "Admin")]
    public IActionResult AdminOnly() => NoContent();
}
