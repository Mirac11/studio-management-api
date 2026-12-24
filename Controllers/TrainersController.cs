using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

/// <summary>
/// Eğitmenler: dersleri veren öğretmenler ve saatlik ücretleri. Listeleme, ekleme, güncelleme, silme ve ücret güncelleme.
/// İş kuralları TrainerService'tedir.
/// </summary>
[ApiController]
[Route("api/trainers")]
public class TrainersController(TrainerService service) : ControllerBase
{
    /// <summary>Bütün eğitmenleri saatlik ücretleriyle listeler.</summary>
    /// <response code="200">Eğitmen listesi.</response>
    [HttpGet("getTrainers")]
    public ActionResult<IReadOnlyList<TrainerDto>> GetTrainers() => Ok(service.GetTrainers());

    /// <summary>Kimliği verilen tek bir eğitmeni getirir.</summary>
    /// <param name="id">Eğitmen kimliği.</param>
    /// <response code="200">Eğitmen bulundu.</response>
    /// <response code="404">Bu kimlikte eğitmen yok.</response>
    [HttpGet("getTrainerById/{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<TrainerDto> GetById(int id) => Ok(service.GetById(id));

    /// <summary>Yeni eğitmen ekler.</summary>
    /// <remarks>Örnek gövde: <c>{ "name": "Selin Aydın", "hourlyFee": 650 }</c>. Ad 2–100 karakter, ücret 0 veya daha büyük olmalı.</remarks>
    /// <response code="201">Eğitmen eklendi.</response>
    /// <response code="400">Ad veya ücret geçersiz.</response>
    [HttpPost("createTrainer")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<TrainerDto> Create(TrainerRequest request)
    {
        var trainer = service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = trainer.Id }, trainer);
    }

    /// <summary>Eğitmenin adını ve saatlik ücretini günceller.</summary>
    /// <param name="id">Güncellenecek eğitmenin kimliği.</param>
    /// <param name="request">Yeni ad ve ücret.</param>
    /// <response code="200">Eğitmen güncellendi.</response>
    /// <response code="400">Ad veya ücret geçersiz.</response>
    /// <response code="404">Bu kimlikte eğitmen yok.</response>
    [HttpPut("updateTrainer/{id:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<TrainerDto> Update(int id, TrainerRequest request) => Ok(service.Update(id, request));

    /// <summary>Eğitmeni siler. Programda dersi olan eğitmen silinmez.</summary>
    /// <param name="id">Silinecek eğitmenin kimliği.</param>
    /// <response code="204">Eğitmen silindi.</response>
    /// <response code="404">Bu kimlikte eğitmen yok.</response>
    /// <response code="409">Eğitmenin programda oturumu var; önce oturumlara başka eğitmen atanmalı.</response>
    [HttpDelete("deleteTrainer/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }

    /// <summary>Eğitmenin saatlik ders ücretini getirir.</summary>
    /// <param name="id">Eğitmen kimliği.</param>
    /// <response code="200">Eğitmen adı ve saatlik ücreti.</response>
    /// <response code="404">Bu kimlikte eğitmen yok.</response>
    [HttpGet("getTrainerFee/{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<TrainerFeeDto> GetFee(int id) => Ok(service.GetTrainerFee(id));

    /// <summary>Eğitmenin yalnızca saatlik ücretini günceller (yönergedeki "eğitmen ücreti güncelleme").</summary>
    /// <param name="id">Eğitmen kimliği.</param>
    /// <param name="request">Yeni saatlik ücret, ör. <c>{ "hourlyFee": 700 }</c>.</param>
    /// <response code="200">Ücret güncellendi.</response>
    /// <response code="400">Ücret geçersiz.</response>
    /// <response code="404">Bu kimlikte eğitmen yok.</response>
    [HttpPut("updateTrainerFee/{id:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<TrainerFeeDto> UpdateFee(int id, TrainerFeeRequest request) => Ok(service.UpdateTrainerFee(id, request));
}
