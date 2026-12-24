using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

/// <summary>Genel Bakış: panelin ana sayfasındaki özet kartları. İstek DashboardService'e iletilir.</summary>
[ApiController]
[Route("api/dashboard")]
public class DashboardController(DashboardService service) : ControllerBase
{
    /// <summary>Ana sayfa özetini getirir: salon, üye ve eğitmen sayıları.</summary>
    /// <response code="200">Özet sayılar.</response>
    [HttpGet("getDashboardSummary")]
    public ActionResult<DashboardSummaryDto> GetSummary()
    {
        return Ok(service.GetSummary());
    }
}
