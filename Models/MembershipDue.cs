namespace StudioManagement.Models;

// Üyenin belirli bir aya ait ödeme tutarını ve ödeme durumunu temsil eder.
// PaidOn, tahsilatın yapıldığı gündür; haftalık/aylık tahsilat raporu bu tarihe göre hesaplanır.
public record MembershipDue(
    int MemberId,
    string Period,
    decimal Amount,
    bool IsPaid,
    DateOnly? PaidOn = null);
