using System.ComponentModel.DataAnnotations;

namespace StudioManagement.DTOs;

// Üye–oturum kaydı. Ekranda kimliklerin yanında üye adı ve oturum bilgisi de gösterilir.
public record BookingDto(
    int Id,
    int SessionId,
    int MemberId,
    string MemberName,
    DateOnly Date,
    string Time,
    string Lesson,
    string Room);

public class BookingRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir oturum seçin.")]
    public int SessionId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir üye seçin.")]
    public int MemberId { get; set; }
}
