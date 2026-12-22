using System.ComponentModel.DataAnnotations;

namespace StudioManagement.DTOs;

// Aidat listesi, aidat ekleme ve ödendi/bekliyor değişikliği için JSON alanları.
public record DueListItemDto(
    int MemberId,
    string MemberName,
    string Period,
    decimal Amount,
    bool IsPaid,
    DateOnly? PaidOn,
    string Currency);

public class DueCreateRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir üye seçin.")]
    public int MemberId { get; set; }

    [Required(ErrorMessage = "Dönem zorunludur (yyyy-MM).")]
    [RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$", ErrorMessage = "Dönem yyyy-MM biçiminde olmalıdır; örnek: 2026-12.")]
    public string Period { get; set; } = "";

    [Required(ErrorMessage = "Tutar zorunludur.")]
    // Sınırlar Türkçe ondalık virgülüne takılmasın diye sabit (invariant) kültürle okunur.
    [Range(typeof(decimal), "0.01", "1000000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Tutar 0'dan büyük ve en fazla 1000000 olmalıdır.")]
    public decimal? Amount { get; set; }
}

public class DueStatusRequest
{
    [Required(ErrorMessage = "Ödeme durumu (isPaid) zorunludur.")]
    public bool? IsPaid { get; set; }
}
