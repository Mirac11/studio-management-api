using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

/// <summary>Raporlar: haftalık ve aylık tahsilat, bekleyen aidattan ayrı. Toplamlar API'de hesaplanır (ReportService).</summary>
[ApiController]
[Route("api/reports")]
public class ReportsController(ReportService service) : ControllerBase
{
    /// <summary>Verilen günün haftalık/aylık tahsilatını, bekleyen aidat toplamını ve son 6 ayı getirir.</summary>
    /// <remarks>
    /// Tahsilat = ödendi işaretlenmiş aidatların ödeme gününe (<c>paid_on</c>) göre toplamı. Bekleyen aidat tahsilata eklenmez.
    /// Örnek: 1000 TL'lik iki aidattan biri ödendiyse tahsilat 1000, bekleyen 1000 olur.
    /// Hafta Pazartesi başlar. Supabase'de toplamlar tek SQL sorgusunda (<c>SUM ... FILTER</c>) hesaplanır; satırlar API'ye taşınmaz.
    /// </remarks>
    /// <param name="date">Rapor günü (yyyy-MM-dd). Boş bırakılırsa bugün kullanılır.</param>
    /// <response code="200">Tahsilat raporu.</response>
    [HttpGet("getCollectionReport")]
    public ActionResult<CollectionReportDto> GetCollectionReport([FromQuery] DateOnly? date)
        => Ok(service.GetCollectionReport(date));
}
