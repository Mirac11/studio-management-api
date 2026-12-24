using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

/// <summary>
/// Aidatlar: üyelerin aylık ödemeleri. Listeleme, aidat ekleme, ödendi/bekliyor değiştirme ve hatalı kaydı silme.
/// İş kuralları MembershipFeeService'tedir.
/// </summary>
[ApiController]
[Route("api/dues")]
public class DuesController(MembershipFeeService service) : ControllerBase
{
    /// <summary>Aidatları dönem ve duruma göre listeler.</summary>
    /// <remarks>Örnek: <c>/api/dues/getDues?period=2026-12&amp;status=pending</c></remarks>
    /// <param name="period">Dönem (yyyy-MM, ör. 2026-12). Boş bırakılırsa bütün dönemler.</param>
    /// <param name="status">paid (ödendi), pending (bekliyor) veya all (hepsi). Boş = all.</param>
    /// <response code="200">Aidat listesi (üye adıyla birlikte).</response>
    /// <response code="400">Dönem biçimi veya status değeri geçersiz.</response>
    [HttpGet("getDues")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<IReadOnlyList<DueListItemDto>> GetDues([FromQuery] string? period, [FromQuery] string? status)
        => Ok(service.GetDues(period, status));

    /// <summary>Bir üyeye yeni dönem aidatı ekler.</summary>
    /// <remarks>
    /// Örnek gövde: <c>{ "memberId": 3, "period": "2026-12", "amount": 1800 }</c>.
    /// Tutar 0'dan büyük olmalı; aynı üyeye aynı dönem için ikinci aidat eklenemez.
    /// Yeni aidat "bekliyor" durumunda oluşur; ödenince updateDueStatus ile işaretlenir ve o gün tahsilata girer.
    /// </remarks>
    /// <response code="201">Aidat eklendi.</response>
    /// <response code="400">Üye yok, dönem biçimi yanlış veya tutar geçersiz.</response>
    /// <response code="409">Bu üyenin bu döneme ait aidatı zaten var.</response>
    [HttpPost("createDue")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<DueListItemDto> Create(DueCreateRequest request)
    {
        var due = service.CreateDue(request);
        return Created($"/api/members/getMemberDue/{due.MemberId}/{due.Period}", due);
    }

    /// <summary>Aidatı ödendi veya bekliyor olarak işaretler.</summary>
    /// <remarks>
    /// Örnek gövde: <c>{ "isPaid": true }</c>. Ödendi yapılınca ödeme günü (<c>paidOn</c>) bugün olur;
    /// bekliyor yapılınca ödeme günü silinir. Rapordaki tahsilat ve bekleyen toplamlar buna göre değişir.
    /// </remarks>
    /// <param name="memberId">Üye kimliği.</param>
    /// <param name="period">Dönem (yyyy-MM).</param>
    /// <param name="request">Yeni durum.</param>
    /// <response code="200">Durum güncellendi.</response>
    /// <response code="400">isPaid alanı eksik veya dönem biçimi yanlış.</response>
    /// <response code="404">Bu üye ve dönem için aidat yok.</response>
    [HttpPut("updateDueStatus/{memberId:int}/{period}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<DueListItemDto> UpdateStatus(int memberId, string period, DueStatusRequest request)
        => Ok(service.UpdateDueStatus(memberId, period, request));

    /// <summary>Hatalı girilmiş bir aidat kaydını siler.</summary>
    /// <remarks>Yalnızca bu üyenin bu dönemdeki aidatı silinir; üye ve diğer aidatlar yerinde kalır.</remarks>
    /// <param name="memberId">Üye kimliği.</param>
    /// <param name="period">Dönem (yyyy-MM).</param>
    /// <response code="204">Aidat silindi.</response>
    /// <response code="404">Bu üye ve dönem için aidat yok.</response>
    [HttpDelete("deleteDue/{memberId:int}/{period}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int memberId, string period)
    {
        service.DeleteDue(memberId, period);
        return NoContent();
    }
}
