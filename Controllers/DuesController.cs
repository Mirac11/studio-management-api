using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Aidatlar ekranı: listeleme, aidat ekleme, ödendi/bekliyor değiştirme ve hatalı kaydı silme.
[ApiController]
[Route("api/dues")]
public class DuesController(MembershipFeeService service) : ControllerBase
{
    // Örnek: /api/dues/getDues?period=2026-12&status=pending
    [HttpGet("getDues")]
    public ActionResult<IReadOnlyList<DueListItemDto>> GetDues([FromQuery] string? period, [FromQuery] string? status)
        => Ok(service.GetDues(period, status));

    [HttpPost("createDue")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<DueListItemDto> Create(DueCreateRequest request)
    {
        var due = service.CreateDue(request);
        return Created($"/api/members/getMemberDue/{due.MemberId}/{due.Period}", due);
    }

    [HttpPut("updateDueStatus/{memberId:int}/{period}")]
    public ActionResult<DueListItemDto> UpdateStatus(int memberId, string period, DueStatusRequest request)
        => Ok(service.UpdateDueStatus(memberId, period, request));

    [HttpDelete("deleteDue/{memberId:int}/{period}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int memberId, string period)
    {
        service.DeleteDue(memberId, period);
        return NoContent();
    }
}
