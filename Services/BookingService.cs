using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Üye–oturum kayıtlarını (ders kayıtları) yönetir.
public class BookingService(IStudioRepository repository, SessionService sessions, MemberService members)
{
    public IReadOnlyList<BookingDto> GetForSession(int sessionId)
    {
        sessions.GetRequired(sessionId);
        return ToDtos(repository.GetBookings(sessionId: sessionId));
    }

    public IReadOnlyList<BookingDto> GetForMember(int memberId)
    {
        members.GetRequiredMember(memberId);
        return ToDtos(repository.GetBookings(memberId: memberId));
    }

    public BookingDto Create(BookingRequest request)
    {
        // Gövdedeki kimlik geçersizse 400 döner; URL'deki kayıt bulunamazsa 404 döner.
        if (repository.GetSession(request.SessionId) is null) throw new ValidationException("Seçilen oturum mevcut değil.");
        if (repository.GetMember(request.MemberId) is null) throw new ValidationException("Seçilen üye mevcut değil.");
        if (repository.GetBookings(request.SessionId, request.MemberId).Count > 0)
            throw new ConflictException("Bu üye bu oturuma zaten kayıtlı.");
        return ToDtos([repository.AddBooking(request.SessionId, request.MemberId)])[0];
    }

    // Yalnızca seçilen kayıt satırı silinir; üye, oturum, aidat ve diğer kayıtlar korunur.
    public void Delete(int id)
    {
        if (repository.GetBooking(id) is null) throw new KeyNotFoundException("Ders kaydı bulunamadı.");
        repository.DeleteBooking(id);
    }

    private IReadOnlyList<BookingDto> ToDtos(IReadOnlyList<Booking> bookings)
    {
        if (bookings.Count == 0) return [];
        var names = repository.GetMembers().ToDictionary(x => x.Id, x => x.Name);
        var sessionIds = bookings.Select(x => x.SessionId).ToHashSet();
        var sessionInfo = sessions.ToDtos(repository.GetSessions().Where(x => sessionIds.Contains(x.Id)).ToArray())
            .ToDictionary(x => x.Id);
        return bookings
            .Select(b => (Booking: b, Session: sessionInfo[b.SessionId]))
            .OrderBy(x => x.Session.Date).ThenBy(x => x.Session.Time).ThenBy(x => names[x.Booking.MemberId])
            .Select(x => new BookingDto(x.Booking.Id, x.Booking.SessionId, x.Booking.MemberId, names[x.Booking.MemberId],
                x.Session.Date, x.Session.Time, x.Session.Lesson, x.Session.Room))
            .ToArray();
    }
}
