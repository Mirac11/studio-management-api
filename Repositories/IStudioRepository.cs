using StudioManagement.Models;

namespace StudioManagement.Repositories;

// Veri okumak veya yazmak için hangi metotların kullanılacağını tanımlar.
// Servis aynı metotları çağırır; verinin bellekten mi veritabanından mı geldiğini bilmez.
public interface IStudioRepository
{
    // Salon
    IReadOnlyList<Room> GetRooms();
    Room? GetRoom(int id);
    Room AddRoom(string name);
    void UpdateRoom(Room room);
    void DeleteRoom(int id);

    // Eğitmen
    IReadOnlyList<Trainer> GetTrainers();
    Trainer? GetTrainer(int id);
    Trainer AddTrainer(string name, decimal hourlyFee);
    void UpdateTrainer(Trainer trainer);
    void DeleteTrainer(int id);

    // Ders türü
    IReadOnlyList<LessonType> GetLessonTypes();
    LessonType? GetLessonType(int id);
    LessonType AddLessonType(string name);
    void UpdateLessonType(LessonType lessonType);
    void DeleteLessonType(int id);

    // Ders programı
    IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null);
    IReadOnlyList<Session> GetSessionsBetween(DateOnly from, DateOnly to);
    Session? GetSession(int id);
    Session AddSession(Session session);
    void UpdateSession(Session session);
    void DeleteSession(int id);
    // Silme korumaları için bağlı kayıt sayısı; liste yüklemek yerine yalnızca sayı döner.
    int CountSessions(int? roomId = null, int? trainerId = null, int? lessonTypeId = null);

    // Üye ve aylık aidat tutarı
    IReadOnlyList<Member> GetMembers();
    Member? GetMember(int id);
    Member AddMember(string name);
    void UpdateMemberName(int id, string name);
    void UpdateMonthlyFee(int id, decimal amount);
    // Üyeyi, ders seçimlerini ve oturum kayıtlarını tek işlemde siler.
    void DeleteMember(int id);

    // Üye ders türü seçimleri
    IReadOnlyList<Enrollment> GetEnrollments(int memberId);
    void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds);
    int CountEnrollments(int lessonTypeId);

    // Üye–oturum kayıtları
    IReadOnlyList<Booking> GetBookings(int? sessionId = null, int? memberId = null);
    Booking? GetBooking(int id);
    Booking AddBooking(int sessionId, int memberId);
    void DeleteBooking(int id);

    // Aylık ödeme kayıtları
    MembershipDue? GetDue(int memberId, string period);
    IReadOnlyList<MembershipDue> GetDues(string? period = null, int? memberId = null, bool? isPaid = null);
    void SaveDue(MembershipDue due);
    void DeleteDue(int memberId, string period);

    // Raporlar: toplamlar kayıtlar belleğe taşınmadan hesaplanır.
    CollectionTotals GetCollectionTotals(DateOnly weekStart, DateOnly weekEnd, DateOnly monthStart, DateOnly monthEnd);
    IReadOnlyList<MonthlyCollection> GetMonthlyCollections(DateOnly from, DateOnly to);
}
