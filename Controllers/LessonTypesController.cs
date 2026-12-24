using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

/// <summary>
/// Ders türleri: stüdyoda verilen dersler (ör. Piyano, Klasik Gitar). Listeleme, ekleme, güncelleme ve silme.
/// İş kuralları LessonTypeService'tedir.
/// </summary>
[ApiController]
[Route("api/lesson-types")]
public class LessonTypesController(LessonTypeService service) : ControllerBase
{
    /// <summary>Bütün ders türlerini ada göre listeler.</summary>
    /// <response code="200">Ders türü listesi.</response>
    [HttpGet("getLessonTypes")]
    public ActionResult<IReadOnlyList<LookupDto>> GetLessonTypes() => Ok(service.GetLessonTypes());

    /// <summary>Kimliği verilen tek bir ders türünü getirir.</summary>
    /// <param name="id">Ders türü kimliği.</param>
    /// <response code="200">Ders türü bulundu.</response>
    /// <response code="404">Bu kimlikte ders türü yok.</response>
    [HttpGet("getLessonTypeById/{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<LookupDto> GetById(int id) => Ok(service.GetById(id));

    /// <summary>Yeni ders türü ekler.</summary>
    /// <remarks>Ad 2–100 karakter olmalı ve tekrar edemez. Örnek gövde: <c>{ "name": "Keman" }</c></remarks>
    /// <response code="201">Ders türü eklendi.</response>
    /// <response code="400">Ad geçersiz.</response>
    /// <response code="409">Aynı adda ders türü zaten var.</response>
    [HttpPost("createLessonType")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<LookupDto> Create(NameRequest request)
    {
        var lessonType = service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = lessonType.Id }, lessonType);
    }

    /// <summary>Ders türünün adını değiştirir.</summary>
    /// <param name="id">Güncellenecek ders türünün kimliği.</param>
    /// <param name="request">Yeni ad.</param>
    /// <response code="200">Ders türü güncellendi.</response>
    /// <response code="400">Ad geçersiz.</response>
    /// <response code="404">Bu kimlikte ders türü yok.</response>
    /// <response code="409">Bu ad başka bir ders türünde kullanılıyor.</response>
    [HttpPut("updateLessonType/{id:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<LookupDto> Update(int id, NameRequest request) => Ok(service.Update(id, request));

    /// <summary>Ders türünü siler. Programda veya üye derslerinde kullanılan tür silinmez.</summary>
    /// <param name="id">Silinecek ders türünün kimliği.</param>
    /// <response code="204">Ders türü silindi.</response>
    /// <response code="404">Bu kimlikte ders türü yok.</response>
    /// <response code="409">Ders türü oturumlarda veya üye derslerinde kullanılıyor; nedeni <c>detail</c> alanında.</response>
    [HttpDelete("deleteLessonType/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }
}
