namespace StudioManagement.Models;

// Rapor toplamları repository'de tek sorguda hesaplanır; servis bu kaydı DTO'ya çevirir.
public record CollectionTotals(
    decimal WeeklyCollected,
    decimal MonthlyCollected,
    decimal PendingTotal,
    int PendingCount);

// Bir aya ait tahsilat toplamı; Month "yyyy-MM" biçimindedir.
public record MonthlyCollection(
    string Month,
    decimal Collected);
