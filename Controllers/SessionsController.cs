using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

/// <summary>
/// Ders programı: belirli gün ve saatte, bir salonda, bir eğitmenle yapılan oturumlar.
/// Listeleme (günlük, haftalık), ekleme, güncelleme ve silme. İş kuralları SessionService'tedir.
/// </summary>
[ApiController]
[Route("api/sessions")]
public class SessionsController(SessionService service) : ControllerBase
{
    /// <summary>Bugünkü oturumları saat sırasıyla getirir (ana sayfadaki "Bugünün programı").</summary>
    /// <response code="200">Bugünün oturumları.</response>
    [HttpGet("getTodaySessions")]
    public ActionResult<IReadOnlyList<TodaySessionDto>> GetToday()
    {
        return Ok(service.GetToday());
    }

    /// <summary>Oturumları listeler; tarihe ve salona göre süzülebilir.</summary>
    /// <param name="date">Gün (yyyy-MM-dd). Boş bırakılırsa bütün günler.</param>
    /// <param name="roomId">Salon kimliği. Boş bırakılırsa bütün salonlar.</param>
    /// <response code="200">Oturum listesi.</response>
    /// <response code="400">Salon kimliği geçersiz.</response>
    /// <response code="404">Bu kimlikte salon yok.</response>
    [HttpGet("getSessions")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<IReadOnlyList<SessionDto>> GetSessions([FromQuery] DateOnly? date, [FromQuery] int? roomId)
        => Ok(service.GetSessions(date, roomId));

    /// <summary>Haftalık takvim için verilen tarihin haftasındaki (Pazartesi–Pazar) oturumları getirir.</summary>
    /// <param name="date">Haftanın herhangi bir günü (yyyy-MM-dd). Boş bırakılırsa bu hafta.</param>
    /// <response code="200">Haftanın oturumları.</response>
    [HttpGet("getWeekSessions")]
    public ActionResult<IReadOnlyList<SessionDto>> GetWeek([FromQuery] DateOnly? date) => Ok(service.GetWeek(date));

    /// <summary>Kimliği verilen tek bir oturumu getirir.</summary>
    /// <param name="id">Oturum kimliği.</param>
    /// <response code="200">Oturum bulundu.</response>
    /// <response code="404">Bu kimlikte oturum yok.</response>
    [HttpGet("getSessionById/{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<SessionDto> GetById(int id)
    {
        return Ok(service.GetById(id));
    }

    /// <summary>Programa yeni oturum ekler.</summary>
    /// <remarks>
    /// Örnek gövde: <c>{ "date": "2026-12-24", "time": "17.00", "lessonTypeId": 1, "roomId": 1, "trainerId": 2 }</c>.
    /// Saat HH.mm biçimindedir. Aynı gün ve saatte salon doluysa veya eğitmen başka dersteyse 409 döner.
    /// </remarks>
    /// <response code="201">Oturum eklendi; Location başlığı yeni oturumun adresini gösterir.</response>
    /// <response code="400">Tarih/saat biçimi yanlış veya ders türü, salon ya da eğitmen mevcut değil.</response>
    /// <response code="409">Salon o saatte dolu veya eğitmen o saatte başka bir derste.</response>
    [HttpPost("createSession")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<SessionDto> Create(SessionRequest request)
    {
        var session = service.Create(request);
        // 201 yanıtının Location başlığı, yeni oturumun okunabileceği adresi gösterir.
        return CreatedAtAction(nameof(GetById), new { id = session.Id }, session);
    }

    /// <summary>Oturumun gününü, saatini, dersini, salonunu veya eğitmenini değiştirir.</summary>
    /// <remarks>Eklemedeki çakışma kuralları burada da geçerlidir; oturum kendisiyle çakışmış sayılmaz.</remarks>
    /// <param name="id">Güncellenecek oturumun kimliği.</param>
    /// <param name="request">Oturumun yeni bilgileri.</param>
    /// <response code="200">Oturum güncellendi.</response>
    /// <response code="400">Alanlardan biri geçersiz.</response>
    /// <response code="404">Bu kimlikte oturum yok.</response>
    /// <response code="409">Yeni saatte salon dolu veya eğitmen başka bir derste.</response>
    [HttpPut("updateSession/{id:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<SessionDto> Update(int id, SessionRequest request)
    {
        return Ok(service.Update(id, request));
    }

    /// <summary>Oturumu programdan siler. Kayıtlı üyesi olan oturum silinmez.</summary>
    /// <remarks>Önce oturum detayından ders kayıtları (bookings) kaldırılmalıdır.</remarks>
    /// <param name="id">Silinecek oturumun kimliği.</param>
    /// <response code="204">Oturum silindi.</response>
    /// <response code="404">Bu kimlikte oturum yok.</response>
    /// <response code="409">Oturumda kayıtlı üye var; nedeni <c>detail</c> alanında.</response>
    [HttpDelete("deleteSession/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }
}
