using System.ComponentModel.DataAnnotations;
using StudioManagement.DTOs;
using StudioManagement.Models;
using StudioManagement.Repositories;

namespace StudioManagement.Services;

// Üye profillerini yönetir; oluşturma veya güncellemede üye adını doğrular.
public class MemberService(IStudioRepository repository)
{
    // Repository'den gelen üye kayıtlarını, ekrana gereken alanları taşıyan DTO'lara çevirir.
    public IReadOnlyList<MemberDto> GetMembers() => repository.GetMembers().Select(ToDto).ToArray();
    public MemberDto GetById(int id) => ToDto(GetRequiredMember(id));
    public MemberDto Create(MemberRequest request) => ToDto(repository.AddMember(InputRules.Name(request.Name, "Üye adı")));
    public MemberDto Update(int id, MemberRequest request)
    {
        GetRequiredMember(id);
        repository.UpdateMemberName(id, InputRules.Name(request.Name, "Üye adı"));
        return GetById(id);
    }

    // Silme kimlikle yapılır: aynı adlı iki üyeden yalnızca seçilen kayıt silinir.
    // Aidat kaydı olan üye silinmez; ödeme geçmişi raporlardan sessizce kaybolmasın.
    public void Delete(int id)
    {
        var member = GetRequiredMember(id);
        var dueCount = repository.GetDues(memberId: id).Count;
        if (dueCount > 0)
            throw new ConflictException($"{member.Name} adlı üyenin {dueCount} aidat kaydı var. Raporlar bozulmasın diye önce Aidatlar ekranından bu kayıtları silin.");
        // Ders seçimleri ve oturum kayıtları yalnızca bağlantıdır; üye ile birlikte silinir.
        repository.DeleteMember(id);
    }

    internal Member GetRequiredMember(int id) => repository.GetMember(id) ?? throw new KeyNotFoundException("Üye bulunamadı.");
    private static MemberDto ToDto(Member member) => new(member.Id, member.Name, member.MonthlyFee);
}
