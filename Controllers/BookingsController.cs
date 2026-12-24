using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

/// <summary>
/// Ders kayıtları: hangi üyenin hangi oturuma kayıtlı olduğu. Listeleme, kayıt ekleme ve yanlış kaydı silme.
/// İş kuralları BookingService'tedir.
/// </summary>
[ApiController]
[Route("api/bookings")]
public class BookingsController(BookingService service) : ControllerBase
{
    /// <summary>Bir oturuma kayıtlı üyeleri listeler.</summary>
    /// <param name="sessionId">Oturum kimliği.</param>
    /// <response code="200">Oturumun kayıt listesi (boş olabilir).</response>
    [HttpGet("getSessionBookings/{sessionId:int}")]
    public ActionResult<IReadOnlyList<BookingDto>> GetForSession(int sessionId) => Ok(service.GetForSession(sessionId));

    /// <summary>Bir üyenin kayıtlı olduğu oturumları listeler.</summary>
    /// <param name="memberId">Üye kimliği.</param>
    /// <response code="200">Üyenin kayıt listesi (boş olabilir).</response>
    [HttpGet("getMemberBookings/{memberId:int}")]
    public ActionResult<IReadOnlyList<BookingDto>> GetForMember(int memberId) => Ok(service.GetForMember(memberId));

    /// <summary>Üyeyi bir oturuma kaydeder.</summary>
    /// <remarks>Örnek gövde: <c>{ "sessionId": 8, "memberId": 3 }</c>. Aynı üye aynı oturuma iki kez kaydedilemez.</remarks>
    /// <response code="201">Kayıt eklendi.</response>
    /// <response code="400">Oturum veya üye mevcut değil.</response>
    /// <response code="409">Bu üye bu oturuma zaten kayıtlı.</response>
    [HttpPost("createBooking")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<BookingDto> Create(BookingRequest request)
    {
        var booking = service.Create(request);
        return Created($"/api/bookings/getSessionBookings/{booking.SessionId}", booking);
    }

    /// <summary>Yanlış yapılmış bir üye–oturum kaydını siler.</summary>
    /// <remarks>Yalnızca bu kayıt satırı silinir; üye, oturum ve diğer kayıtlar yerinde kalır.</remarks>
    /// <param name="id">Kayıt (booking) kimliği; oturum veya üye kimliği değil.</param>
    /// <response code="204">Kayıt silindi.</response>
    /// <response code="404">Bu kimlikte kayıt yok.</response>
    [HttpDelete("deleteBooking/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }
}
