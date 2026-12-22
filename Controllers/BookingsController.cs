using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Üye–oturum kayıtlarını (ders kayıtları) listeler, ekler ve yanlış kaydı siler.
[ApiController]
[Route("api/bookings")]
public class BookingsController(BookingService service) : ControllerBase
{
    [HttpGet("getSessionBookings/{sessionId:int}")]
    public ActionResult<IReadOnlyList<BookingDto>> GetForSession(int sessionId) => Ok(service.GetForSession(sessionId));

    [HttpGet("getMemberBookings/{memberId:int}")]
    public ActionResult<IReadOnlyList<BookingDto>> GetForMember(int memberId) => Ok(service.GetForMember(memberId));

    [HttpPost("createBooking")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<BookingDto> Create(BookingRequest request)
    {
        var booking = service.Create(request);
        return Created($"/api/bookings/getSessionBookings/{booking.SessionId}", booking);
    }

    // Yalnızca bu kayıt satırı silinir; üye ve oturum yerinde kalır.
    [HttpDelete("deleteBooking/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }
}
