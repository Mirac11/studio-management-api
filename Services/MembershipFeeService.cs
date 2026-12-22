using System.ComponentModel.DataAnnotations;
using System.Globalization;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Varsayılan aylık aidatı ve her aya ait gerçek ödeme kaydını ayrı yönetir.
public class MembershipFeeService(IStudioRepository repository, MemberService members, StudioClock clock)
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public MonthlyFeeDto GetMonthlyFee(int id) => new(id, members.GetRequiredMember(id).MonthlyFee, "TRY");

    // Aylık aidat tutarını değiştirir; örneğin Aralık ayına ait bir ödeme kaydı oluşturmaz.
    public MonthlyFeeDto UpdateMonthlyFee(int id, MonthlyFeeRequest request)
    {
        members.GetRequiredMember(id);
        repository.UpdateMonthlyFee(id, InputRules.Money(request.MonthlyFee, "Aylık aidat"));
        return GetMonthlyFee(id);
    }

    public MembershipDueDto GetDue(int id, string period)
    {
        var member = members.GetRequiredMember(id);
        InputRules.Period(period);
        var due = repository.GetDue(id, period);
        // Kayıt yoksa sadece önerilen tutar gösterilir; ödeme yapılmış sayılmaz.
        return new MembershipDueDto(id, period, due?.Amount ?? member.MonthlyFee,
            due?.IsPaid ?? false, due is not null, "TRY", due?.PaidOn);
    }

    public MembershipDueDto UpdateDue(int id, string period, MembershipDueRequest request)
    {
        members.GetRequiredMember(id);
        InputRules.Period(period);
        var amount = InputRules.Money(request.Amount, "Dönem tutarı");
        if (request.IsPaid is null) throw new ValidationException("isPaid alanı zorunludur.");
        var existing = repository.GetDue(id, period);
        repository.SaveDue(new MembershipDue(id, period, amount, request.IsPaid.Value, PaidOnFor(existing, request.IsPaid.Value)));
        return GetDue(id, period);
    }

    // Aidatlar ekranı: dönem ve durum (paid / pending / all) filtresi isteğe bağlıdır.
    public IReadOnlyList<DueListItemDto> GetDues(string? period, string? status)
    {
        if (!string.IsNullOrEmpty(period)) InputRules.Period(period);
        bool? isPaid = status switch
        {
            null or "" or "all" => null,
            "paid" => true,
            "pending" => false,
            _ => throw new ValidationException("status yalnızca paid, pending veya all olabilir.")
        };
        var names = repository.GetMembers().ToDictionary(x => x.Id, x => x.Name);
        return repository.GetDues(string.IsNullOrEmpty(period) ? null : period, null, isPaid)
            .Select(x => ToListItem(x, names[x.MemberId]))
            .OrderByDescending(x => x.Period).ThenBy(x => x.MemberName, StringComparer.Create(Turkish, true))
            .ToArray();
    }

    // Yeni aidat "bekliyor" durumunda oluşur; aynı üye ve dönem için ikinci kayıt açılmaz.
    public DueListItemDto CreateDue(DueCreateRequest request)
    {
        var member = repository.GetMember(request.MemberId) ?? throw new ValidationException("Seçilen üye mevcut değil.");
        InputRules.Period(request.Period);
        var amount = InputRules.Money(request.Amount, "Aidat tutarı");
        if (amount == 0) throw new ValidationException("Aidat tutarı 0'dan büyük olmalıdır.");
        if (repository.GetDue(member.Id, request.Period) is not null)
            throw new ConflictException($"{member.Name} için {request.Period} aidatı zaten kayıtlı. Listeden durumunu değiştirebilirsiniz.");
        var due = new MembershipDue(member.Id, request.Period, amount, false);
        repository.SaveDue(due);
        return ToListItem(due, member.Name);
    }

    // Ödendi/bekliyor değişikliği: ödendi yapılınca tahsilat günü bugün olarak kaydedilir.
    public DueListItemDto UpdateDueStatus(int memberId, string period, DueStatusRequest request)
    {
        InputRules.Period(period);
        var member = members.GetRequiredMember(memberId);
        var due = repository.GetDue(memberId, period) ?? throw new KeyNotFoundException("Aidat kaydı bulunamadı.");
        var isPaid = request.IsPaid ?? throw new ValidationException("isPaid alanı zorunludur.");
        var updated = due with { IsPaid = isPaid, PaidOn = PaidOnFor(due, isPaid) };
        repository.SaveDue(updated);
        return ToListItem(updated, member.Name);
    }

    // Hatalı girilmiş aidat kaydını siler; üye ve diğer dönemler etkilenmez.
    public void DeleteDue(int memberId, string period)
    {
        InputRules.Period(period);
        members.GetRequiredMember(memberId);
        if (repository.GetDue(memberId, period) is null) throw new KeyNotFoundException("Aidat kaydı bulunamadı.");
        repository.DeleteDue(memberId, period);
    }

    // Zaten ödenmiş kaydın tahsilat günü korunur; bekliyor yapılırsa tarih silinir.
    private DateOnly? PaidOnFor(MembershipDue? existing, bool isPaid) =>
        !isPaid ? null : existing is { IsPaid: true, PaidOn: not null } ? existing.PaidOn : clock.Today;

    private static DueListItemDto ToListItem(MembershipDue due, string memberName) =>
        new(due.MemberId, memberName, due.Period, due.Amount, due.IsPaid, due.PaidOn, "TRY");
}
