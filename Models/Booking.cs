namespace StudioManagement.Models;

// Bir üyenin belirli bir oturuma (ör. Perşembe 17.00 Bağlama) kaydını tutar.
// Enrollment'tan farkı: Enrollment ders türüne ilgidir, Booking tarihli oturuma katılımdır.
public record Booking(
    int Id,
    int SessionId,
    int MemberId);
