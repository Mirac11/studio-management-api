using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Programı filtreler, oturumu doğrular, salon/eğitmen çakışmasını ve kayıtlı üyesi olan oturumun silinmesini engeller.
public class SessionService(IStudioRepository repository, StudioClock clock)
{
    public IReadOnlyList<TodaySessionDto> GetToday()
    {
        return ToDtos(repository.GetSessions(clock.Today))
            .Select(x => new TodaySessionDto(x.Id, x.Time, x.Lesson, x.Room, x.Trainer))
            .ToArray();
    }

    public IReadOnlyList<SessionDto> GetSessions(DateOnly? date, int? roomId)
    {
        if (roomId.HasValue && roomId <= 0)
            throw new ValidationException("Salon kimliği pozitif olmalıdır.");
        if (roomId.HasValue && repository.GetRoom(roomId.Value) is null)
            throw new KeyNotFoundException("Salon bulunamadı.");
        return ToDtos(repository.GetSessions(date, roomId));
    }

    // Haftalık takvim: verilen günün haftası (Pazartesi-Pazar) tek sorguda okunur.
    public IReadOnlyList<SessionDto> GetWeek(DateOnly? date)
    {
        var monday = StudioClock.WeekStart(date ?? clock.Today);
        return ToDtos(repository.GetSessionsBetween(monday, monday.AddDays(6)));
    }

    public SessionDto GetById(int id) => ToDtos([GetRequired(id)])[0];

    public SessionDto Create(SessionRequest request)
    {
        var session = ValidateAndMap(0, request);
        return ToDtos([repository.AddSession(session)])[0];
    }

    public SessionDto Update(int id, SessionRequest request)
    {
        GetRequired(id);
        var session = ValidateAndMap(id, request);
        repository.UpdateSession(session);
        return ToDtos([session])[0];
    }

    // Kayıtlı üyesi olan oturum silinmez; önce yanlış/iptal kayıtlar tek tek kaldırılır.
    public void Delete(int id)
    {
        GetRequired(id);
        var bookingCount = repository.GetBookings(sessionId: id).Count;
        if (bookingCount > 0)
            throw new ConflictException($"Bu oturumda {bookingCount} kayıtlı üye var. Silmeden önce oturum detayından ders kayıtlarını kaldırın.");
        repository.DeleteSession(id);
    }

    internal Session GetRequired(int id) => repository.GetSession(id) ?? throw new KeyNotFoundException("Oturum bulunamadı.");

    private Session ValidateAndMap(int id, SessionRequest request)
    {
        if (request.Date is null || request.Date == DateOnly.MinValue)
            throw new ValidationException("Geçerli bir tarih girin (yyyy-MM-dd).");
        if (!TimeOnly.TryParseExact(request.Time, "HH.mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            throw new ValidationException("Saat HH.mm biçiminde olmalıdır; örnek: 17.00.");
        if (repository.GetLessonType(request.LessonTypeId) is null)
            throw new ValidationException("Seçilen ders türü mevcut değil.");
        var room = repository.GetRoom(request.RoomId) ?? throw new ValidationException("Seçilen salon mevcut değil.");
        var trainer = repository.GetTrainer(request.TrainerId) ?? throw new ValidationException("Seçilen eğitmen mevcut değil.");

        // Aynı gün ve saatte aynı salon veya aynı eğitmen iki oturuma verilemez.
        var sameTime = repository.GetSessions(request.Date).Where(x => x.Id != id && x.Time == time).ToArray();
        if (sameTime.Any(x => x.RoomId == room.Id))
            throw new ConflictException($"{room.Name} {request.Date:dd.MM.yyyy} {request.Time} saatinde dolu. Başka salon veya saat seçin.");
        if (sameTime.Any(x => x.TrainerId == trainer.Id))
            throw new ConflictException($"{trainer.Name} {request.Date:dd.MM.yyyy} {request.Time} saatinde başka bir derste.");

        return new Session(id, request.Date.Value, time, request.LessonTypeId, request.RoomId, request.TrainerId);
    }

    // Oturum kimliklerle saklanır; ekranda ders, salon ve eğitmen adları da gerekir.
    // Adlar liste başına bir kez okunur; her oturum için ayrı sorgu atılmaz.
    internal IReadOnlyList<SessionDto> ToDtos(IReadOnlyList<Session> sessions)
    {
        if (sessions.Count == 0) return [];
        var lessons = repository.GetLessonTypes().ToDictionary(x => x.Id, x => x.Name);
        var rooms = repository.GetRooms().ToDictionary(x => x.Id, x => x.Name);
        var trainers = repository.GetTrainers().ToDictionary(x => x.Id, x => x.Name);
        return sessions.Select(s => new SessionDto(s.Id, s.Date, s.Time.ToString("HH.mm", CultureInfo.InvariantCulture),
            s.LessonTypeId, lessons[s.LessonTypeId], s.RoomId, rooms[s.RoomId], s.TrainerId, trainers[s.TrainerId])).ToArray();
    }
}
