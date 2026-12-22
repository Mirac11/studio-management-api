using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Raporlar ekranının tahsilat özetini döndürür. date verilmezse bugün kullanılır.
[ApiController]
[Route("api/reports")]
public class ReportsController(ReportService service) : ControllerBase
{
    [HttpGet("getCollectionReport")]
    public ActionResult<CollectionReportDto> GetCollectionReport([FromQuery] DateOnly? date)
        => Ok(service.GetCollectionReport(date));
}
