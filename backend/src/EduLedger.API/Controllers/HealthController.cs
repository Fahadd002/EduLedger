using Microsoft.AspNetCore.Mvc;

namespace EduLedger.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok", service = "EduLedger.Server" });
}