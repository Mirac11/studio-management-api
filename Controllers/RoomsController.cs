using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

/// <summary>
/// Salonlar: stüdyodaki derslerin yapıldığı odalar (ör. Piyano Odası). Listeleme, ekleme, güncelleme ve silme.
/// İş kuralları RoomService'tedir.
/// </summary>
[ApiController]
[Route("api/rooms")]
public class RoomsController(RoomService service) : ControllerBase
{
    /// <summary>Bütün salonları ada göre listeler.</summary>
    /// <response code="200">Salon listesi.</response>
    [HttpGet("getRooms")]
    public ActionResult<IReadOnlyList<LookupDto>> GetRooms() => Ok(service.GetRooms());

    /// <summary>Kimliği verilen tek bir salonu getirir.</summary>
    /// <param name="id">Salon kimliği (ör. 1).</param>
    /// <response code="200">Salon bulundu.</response>
    /// <response code="404">Bu kimlikte salon yok.</response>
    [HttpGet("getRoomById/{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<LookupDto> GetById(int id) => Ok(service.GetById(id));

    /// <summary>Yeni salon ekler.</summary>
    /// <remarks>Ad 2–100 karakter olmalı ve başka bir salonla aynı olamaz. Örnek gövde: <c>{ "name": "Kayıt Odası" }</c></remarks>
    /// <response code="201">Salon eklendi; Location başlığı yeni salonun adresini gösterir.</response>
    /// <response code="400">Ad boş veya çok kısa/uzun.</response>
    /// <response code="409">Aynı adda salon zaten var.</response>
    [HttpPost("createRoom")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<LookupDto> Create(NameRequest request)
    {
        var room = service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = room.Id }, room);
    }

    /// <summary>Salonun adını değiştirir.</summary>
    /// <param name="id">Güncellenecek salonun kimliği.</param>
    /// <param name="request">Yeni ad.</param>
    /// <response code="200">Salon güncellendi.</response>
    /// <response code="400">Ad geçersiz.</response>
    /// <response code="404">Bu kimlikte salon yok.</response>
    /// <response code="409">Bu ad başka bir salonda kullanılıyor.</response>
    [HttpPut("updateRoom/{id:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<LookupDto> Update(int id, NameRequest request) => Ok(service.Update(id, request));

    /// <summary>Salonu siler. Programda oturumu olan salon silinmez.</summary>
    /// <remarks>
    /// Silmeden önce RoomService.Delete salona bağlı oturumları sayar. Oturum varsa 409 döner ve
    /// <c>detail</c> alanı nedeni söyler (ör. "Piyano Odası salonunda 24 oturum var…"). Arayüz bu metni kırmızı uyarıda gösterir.
    /// </remarks>
    /// <param name="id">Silinecek salonun kimliği.</param>
    /// <response code="204">Salon silindi (gövde yok).</response>
    /// <response code="404">Bu kimlikte salon yok.</response>
    /// <response code="409">Salonun programda oturumu var; önce oturumlar taşınmalı veya silinmeli.</response>
    [HttpDelete("deleteRoom/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }
}
