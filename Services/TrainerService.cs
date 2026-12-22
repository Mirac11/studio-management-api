using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Eğitmen listesini ve saatlik ücret bilgisini yönetir.
public class TrainerService(IStudioRepository repository)
{
    public IReadOnlyList<TrainerDto> GetTrainers() => repository.GetTrainers().Select(ToDto).ToArray();
    public TrainerDto GetById(int id) => ToDto(GetRequired(id));

    public TrainerDto Create(TrainerRequest request)
    {
        var name = InputRules.Name(request.Name, "Eğitmen adı");
        var fee = InputRules.Money(request.HourlyFee, "Saatlik ücret");
        return ToDto(repository.AddTrainer(name, fee));
    }

    public TrainerDto Update(int id, TrainerRequest request)
    {
        GetRequired(id);
        var trainer = new Trainer(id, InputRules.Name(request.Name, "Eğitmen adı"), InputRules.Money(request.HourlyFee, "Saatlik ücret"));
        repository.UpdateTrainer(trainer);
        return ToDto(trainer);
    }

    public void Delete(int id)
    {
        var trainer = GetRequired(id);
        var sessionCount = repository.CountSessions(trainerId: id);
        if (sessionCount > 0)
            throw new ConflictException($"{trainer.Name} {sessionCount} oturumun eğitmeni. Silmeden önce bu oturumlara başka eğitmen atayın veya silin.");
        repository.DeleteTrainer(id);
    }

    public TrainerFeeDto GetTrainerFee(int id)
    {
        var trainer = GetRequired(id);
        return new TrainerFeeDto(trainer.Id, trainer.HourlyFee, "TRY");
    }

    public TrainerFeeDto UpdateTrainerFee(int id, TrainerFeeRequest request)
    {
        var trainer = GetRequired(id);
        var amount = InputRules.Money(request.HourlyFee, "Saatlik ücret");
        repository.UpdateTrainer(trainer with { HourlyFee = amount });
        return GetTrainerFee(id);
    }

    private Trainer GetRequired(int id) => repository.GetTrainer(id) ?? throw new KeyNotFoundException("Eğitmen bulunamadı.");
    private static TrainerDto ToDto(Trainer trainer) => new(trainer.Id, trainer.Name, trainer.HourlyFee);
}
