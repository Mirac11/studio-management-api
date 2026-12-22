using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Haftalık ve aylık tahsilatı bekleyen aidatlardan ayrı hesaplar.
// Tahsilat = ödendi işaretlenmiş aidatların tutarı, tahsilat gününe (paid_on) göre.
// Bekleyen = henüz ödenmemiş aidatlar; tahsilata hiçbir zaman eklenmez.
public class ReportService(IStudioRepository repository, StudioClock clock)
{
    public CollectionReportDto GetCollectionReport(DateOnly? date)
    {
        var day = date ?? clock.Today;
        var weekStart = StudioClock.WeekStart(day);
        var weekEnd = weekStart.AddDays(6);
        var monthStart = new DateOnly(day.Year, day.Month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        // Toplamları repository veritabanında hesaplar; API'ye yalnızca dört sayı gelir.
        var totals = repository.GetCollectionTotals(weekStart, weekEnd, monthStart, monthEnd);

        // Son altı ay: tahsilatı olmayan ay da grafikte 0 olarak görünsün.
        var firstMonth = monthStart.AddMonths(-5);
        var collected = repository.GetMonthlyCollections(firstMonth, monthEnd).ToDictionary(x => x.Month, x => x.Collected);
        var months = Enumerable.Range(0, 6)
            .Select(i => firstMonth.AddMonths(i).ToString("yyyy-MM", CultureInfo.InvariantCulture))
            .Select(m => new MonthTotalDto(m, collected.GetValueOrDefault(m)))
            .ToArray();

        return new CollectionReportDto(day, weekStart, weekEnd, monthStart.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            totals.WeeklyCollected, totals.MonthlyCollected, totals.PendingTotal, totals.PendingCount, months, "TRY");
    }
}
