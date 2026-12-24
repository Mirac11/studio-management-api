using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

/// <summary>
/// Üyeler: stüdyoya kayıtlı öğrenciler. Üye ekleme/güncelleme/silme, üyenin seçtiği dersler,
/// aylık aidat tutarı ve dönem aidatı. İstekler MemberService, MemberLessonService ve MembershipFeeService'e gider.
/// </summary>
[ApiController]
[Route("api/members")]
public class MembersController(
    MemberService members,
    MemberLessonService lessons,
    MembershipFeeService fees) : ControllerBase
{
    /// <summary>Bütün üyeleri aylık aidat tutarlarıyla listeler.</summary>
    /// <response code="200">Üye listesi.</response>
    [HttpGet("getMembers")]
    public ActionResult<IReadOnlyList<MemberDto>> GetMembers()
    {
        // Listeyi MemberService'ten alıp 200 OK ile arayüze döndürür.
        return Ok(members.GetMembers());
    }

    /// <summary>Kimliği verilen tek bir üyeyi getirir.</summary>
    /// <param name="id">Üye kimliği.</param>
    /// <response code="200">Üye bulundu.</response>
    /// <response code="404">Bu kimlikte üye yok.</response>
    [HttpGet("getMemberById/{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<MemberDto> GetById(int id)
    {
        return Ok(members.GetById(id));
    }

    /// <summary>Yeni üye ekler.</summary>
    /// <remarks>Örnek gövde: <c>{ "name": "Ada Yıldız" }</c>. Aynı adla ikinci üye eklenebilir; üyeler kimlikle ayrılır.</remarks>
    /// <response code="201">Üye eklendi.</response>
    /// <response code="400">Ad boş veya çok kısa/uzun.</response>
    [HttpPost("createMember")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<MemberDto> Create(MemberRequest request)
    {
        var member = members.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = member.Id }, member);
    }

    /// <summary>Üyenin adını günceller.</summary>
    /// <param name="id">Güncellenecek üyenin kimliği.</param>
    /// <param name="request">Yeni ad.</param>
    /// <response code="200">Üye güncellendi.</response>
    /// <response code="400">Ad geçersiz.</response>
    /// <response code="404">Bu kimlikte üye yok.</response>
    [HttpPut("updateMember/{id:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<MemberDto> Update(int id, MemberRequest request)
    {
        return Ok(members.Update(id, request));
    }

    /// <summary>Üyeyi kimliğiyle siler; aynı adlı başka üye etkilenmez.</summary>
    /// <remarks>
    /// Silme adla değil kimlikle yapılır, bu yüzden aynı adlı iki üyeden yalnızca seçilen silinir.
    /// Üyenin ders seçimleri ve oturum kayıtları da birlikte silinir. Aidat kaydı olan üye, raporlar bozulmasın diye silinmez (409).
    /// </remarks>
    /// <param name="id">Silinecek üyenin kimliği.</param>
    /// <response code="204">Üye silindi.</response>
    /// <response code="404">Bu kimlikte üye yok.</response>
    /// <response code="409">Üyenin aidat kaydı var; önce Aidatlar ekranından silinmeli.</response>
    [HttpDelete("deleteMember/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public IActionResult Delete(int id)
    {
        members.Delete(id);
        return NoContent();
    }

    /// <summary>Üyenin seçtiği ders türlerini getirir.</summary>
    /// <param name="id">Üye kimliği.</param>
    /// <response code="200">Üyenin dersleri.</response>
    /// <response code="404">Bu kimlikte üye yok.</response>
    [HttpGet("getMemberLessons/{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<MemberLessonsDto> GetLessons(int id)
    {
        return Ok(lessons.GetLessons(id));
    }

    /// <summary>Üyenin ders seçimini baştan yazar.</summary>
    /// <remarks>Örnek gövde: <c>{ "lessonTypeIds": [1, 3] }</c>. Bütün dersleri kaldırmak için boş dizi gönderin. Aynı ders iki kez seçilemez.</remarks>
    /// <param name="id">Üye kimliği.</param>
    /// <param name="request">Seçilen ders türü kimlikleri.</param>
    /// <response code="200">Ders seçimi güncellendi.</response>
    /// <response code="400">Dizi eksik, tekrar eden veya mevcut olmayan ders var.</response>
    /// <response code="404">Bu kimlikte üye yok.</response>
    [HttpPut("updateMemberLessons/{id:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<MemberLessonsDto> UpdateLessons(int id, MemberLessonsRequest request)
    {
        return Ok(lessons.UpdateLessons(id, request));
    }

    /// <summary>Üyenin aylık aidat tutarını getirir.</summary>
    /// <param name="id">Üye kimliği.</param>
    /// <response code="200">Aylık aidat tutarı.</response>
    /// <response code="404">Bu kimlikte üye yok.</response>
    [HttpGet("getMemberMonthlyFee/{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<MonthlyFeeDto> GetMonthlyFee(int id)
    {
        return Ok(fees.GetMonthlyFee(id));
    }

    /// <summary>Üyenin aylık aidat tutarını değiştirir.</summary>
    /// <remarks>Örnek gövde: <c>{ "monthlyFee": 1800 }</c>. Tutar 0–1000000 arasında olmalı. Daha önce açılmış dönem aidatları değişmez.</remarks>
    /// <param name="id">Üye kimliği.</param>
    /// <param name="request">Yeni aylık tutar.</param>
    /// <response code="200">Aylık aidat güncellendi.</response>
    /// <response code="400">Tutar geçersiz.</response>
    /// <response code="404">Bu kimlikte üye yok.</response>
    [HttpPut("updateMemberMonthlyFee/{id:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<MonthlyFeeDto> UpdateMonthlyFee(int id, MonthlyFeeRequest request)
    {
        return Ok(fees.UpdateMonthlyFee(id, request));
    }

    /// <summary>Üyenin bir dönemdeki aidatını getirir.</summary>
    /// <param name="id">Üye kimliği.</param>
    /// <param name="period">Dönem (yyyy-MM, ör. 2026-12).</param>
    /// <response code="200">Dönem aidatı.</response>
    /// <response code="400">Dönem biçimi yanlış.</response>
    /// <response code="404">Üye veya bu döneme ait aidat yok.</response>
    [HttpGet("getMemberDue/{id:int}/{period}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<MembershipDueDto> GetDue(int id, string period)
    {
        return Ok(fees.GetDue(id, period));
    }

    /// <summary>Üyenin bir dönemdeki aidatının tutarını ve ödeme durumunu yazar (başlangıç projesindeki uç nokta).</summary>
    /// <remarks>Örnek gövde: <c>{ "amount": 1800, "isPaid": true }</c>. Aidatlar ekranı bunun yerine /api/dues uç noktalarını kullanır.</remarks>
    /// <param name="id">Üye kimliği.</param>
    /// <param name="period">Dönem (yyyy-MM).</param>
    /// <param name="request">Tutar ve ödeme durumu.</param>
    /// <response code="200">Aidat kaydedildi.</response>
    /// <response code="400">Tutar, durum veya dönem geçersiz.</response>
    /// <response code="404">Bu kimlikte üye yok.</response>
    [HttpPut("updateMemberDue/{id:int}/{period}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<MembershipDueDto> UpdateDue(int id, string period, MembershipDueRequest request)
    {
        return Ok(fees.UpdateDue(id, period, request));
    }
}
