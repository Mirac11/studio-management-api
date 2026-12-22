namespace StudioManagement.Services;

// Sunucunun konumu değişse bile “bugün” hesabı İstanbul saatine göre yapılır.
public class StudioClock
{
    private readonly TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone));

    // Haftayı Türkiye'deki gibi Pazartesi başlatır: Perşembe 24 Aralık → Pazartesi 21 Aralık.
    public static DateOnly WeekStart(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
}
