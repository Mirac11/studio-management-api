namespace StudioManagement.DTOs;

// Raporlar ekranının tek yanıtı. Tahsilat (ödenmiş) ve bekleyen tutar ayrı alanlardır.
public record CollectionReportDto(
    DateOnly Date,
    DateOnly WeekStart,
    DateOnly WeekEnd,
    string Month,
    decimal WeeklyCollected,
    decimal MonthlyCollected,
    decimal PendingTotal,
    int PendingCount,
    IReadOnlyList<MonthTotalDto> LastSixMonths,
    string Currency);

public record MonthTotalDto(string Month, decimal Collected);
