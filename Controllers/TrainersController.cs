using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Eğitmen listesi, ekleme/güncelleme/silme ve saatlik ücret isteklerini karşılar.
[ApiController]
[Route("api/trainers")]
public class TrainersController(TrainerService service) : ControllerBase
{
    [HttpGet("getTrainers")]
    public ActionResult<IReadOnlyList<TrainerDto>> GetTrainers() => Ok(service.GetTrainers());

    [HttpGet("getTrainerById/{id:int}")]
    public ActionResult<TrainerDto> GetById(int id) => Ok(service.GetById(id));

    [HttpPost("createTrainer")]
    public ActionResult<TrainerDto> Create(TrainerRequest request)
    {
        var trainer = service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = trainer.Id }, trainer);
    }

    [HttpPut("updateTrainer/{id:int}")]
    public ActionResult<TrainerDto> Update(int id, TrainerRequest request) => Ok(service.Update(id, request));

    [HttpDelete("deleteTrainer/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }

    [HttpGet("getTrainerFee/{id:int}")]
    public ActionResult<TrainerFeeDto> GetFee(int id) => Ok(service.GetTrainerFee(id));

    [HttpPut("updateTrainerFee/{id:int}")]
    public ActionResult<TrainerFeeDto> UpdateFee(int id, TrainerFeeRequest request) => Ok(service.UpdateTrainerFee(id, request));
}
