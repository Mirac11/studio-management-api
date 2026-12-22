using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Ders türlerini yönetir. Programda veya üye seçimlerinde kullanılan türün silinmesini engeller.
public class LessonTypeService(IStudioRepository repository)
{
    public IReadOnlyList<LookupDto> GetLessonTypes() => repository.GetLessonTypes().Select(ToDto).ToArray();
    public LookupDto GetById(int id) => ToDto(GetRequired(id));

    public LookupDto Create(NameRequest request) => ToDto(repository.AddLessonType(ValidateUniqueName(0, request.Name)));

    public LookupDto Update(int id, NameRequest request)
    {
        GetRequired(id);
        var lessonType = new LessonType(id, ValidateUniqueName(id, request.Name));
        repository.UpdateLessonType(lessonType);
        return ToDto(lessonType);
    }

    public void Delete(int id)
    {
        var lessonType = GetRequired(id);
        var sessionCount = repository.CountSessions(lessonTypeId: id);
        if (sessionCount > 0)
            throw new ConflictException($"{lessonType.Name} dersi programda {sessionCount} oturumda kullanılıyor. Önce bu oturumları silin veya başka derse çevirin.");
        var enrollmentCount = repository.CountEnrollments(id);
        if (enrollmentCount > 0)
            throw new ConflictException($"{enrollmentCount} üye {lessonType.Name} dersini seçmiş. Önce üyelerin ders seçimlerinden kaldırın.");
        repository.DeleteLessonType(id);
    }

    private LessonType GetRequired(int id) => repository.GetLessonType(id) ?? throw new KeyNotFoundException("Ders türü bulunamadı.");

    private string ValidateUniqueName(int id, string? value)
    {
        var name = InputRules.Name(value, "Ders türü adı");
        if (repository.GetLessonTypes().Any(x => x.Id != id && string.Equals(x.Name, name, StringComparison.CurrentCultureIgnoreCase)))
            throw new ConflictException($"{name} adında bir ders türü zaten var.");
        return name;
    }

    private static LookupDto ToDto(LessonType lessonType) => new(lessonType.Id, lessonType.Name);
}
