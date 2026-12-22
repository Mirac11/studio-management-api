using System.Globalization;
using StudioManagement.Models;
using StudioManagement.Services;

namespace StudioManagement.Repositories;

// Veritabanı olmadan çalışabilmek için Tını Müzik Stüdyosu örnek kayıtlarını uygulama belleğinde tutar.
// Aynı veriler database/02_seed.sql ile Supabase'e de yüklenir.
public class MockStudioRepository : IStudioRepository
{
    private readonly object gate = new();
    private readonly List<Room> rooms = [new(1, "Piyano Odası"), new(2, "Davul Odası"), new(3, "Prova Salonu")];
    private readonly List<Trainer> trainers =
        [new(1, "Aslı", 700), new(2, "Mert", 650), new(3, "Kaan", 650), new(4, "İrem", 750), new(5, "Deniz", 600)];
    private readonly List<LessonType> lessonTypes =
    [
        new(1, "Piyano"), new(2, "Klasik Gitar"), new(3, "Davul"), new(4, "Şan"),
        new(5, "Bağlama"), new(6, "Elektro Gitar"), new(7, "Grup Provası")
    ];
    private readonly List<Member> members =
    [
        new(1, "Ada Yıldız", 2000), new(2, "Can Demir", 1800), new(3, "Ela Kaya", 2000), new(4, "Mina Aksoy", 2200),
        new(5, "Ali Şahin", 1800), new(6, "Ege Arslan", 2000), new(7, "Su Çelik", 2200), new(8, "Arda Koç", 1800),
        new(9, "Nil Öztürk", 2000), new(10, "Kerem Aydın", 1800), new(11, "Selin Polat", 2200)
    ];
    private readonly List<Enrollment> enrollments;
    private readonly List<Session> sessions = [];
    private readonly List<Booking> bookings = [];
    private readonly List<MembershipDue> dues;
    private int nextRoomId = 4, nextTrainerId = 6, nextLessonTypeId = 8, nextMemberId = 12, nextSessionId = 1, nextBookingId = 1;
    private readonly StudioClock clock;
    private readonly bool dailyDemoDates;
    private readonly DateOnly seedDate;

    // Her gün aynı yedi ders: saat, ders türü, salon, eğitmen.
    private static readonly (int Hour, int Minute, int Lesson, int Room, int Trainer)[] DailyPlan =
    [
        (10, 0, 1, 1, 1), (11, 30, 2, 3, 2), (14, 0, 3, 2, 3), (15, 30, 4, 1, 4),
        (17, 0, 5, 3, 5), (18, 30, 6, 2, 2), (20, 0, 7, 3, 3)
    ];

    public MockStudioRepository(StudioClock clock, bool dailyDemoDates = false)
    {
        this.clock = clock;
        this.dailyDemoDates = dailyDemoDates;
        var today = clock.Today;
        seedDate = today;
        enrollments = members.Select(m => new Enrollment(m.Id, (m.Id - 1) % 7 + 1)).ToList();

        // Bu hafta ve gelecek hafta, Pazartesi-Cumartesi her gün yedi oturum.
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        for (var day = 0; day < 13; day++)
        {
            if (day == 6) continue; // Pazar kapalı
            foreach (var plan in DailyPlan)
            {
                var session = new Session(nextSessionId++, monday.AddDays(day), new TimeOnly(plan.Hour, plan.Minute),
                    plan.Lesson, plan.Room, plan.Trainer);
                sessions.Add(session);
                foreach (var member in members.Where(m => (m.Id + session.Id) % 4 == 0))
                    bookings.Add(new Booking(nextBookingId++, session.Id, member.Id));
            }
        }

        // Geçen ay herkes ödedi; bu ay ilk yedi üye ödedi, kalanlar bekliyor.
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        var lastMonth = thisMonth.AddMonths(-1);
        dues = members.Select(m => new MembershipDue(m.Id, Period(lastMonth), m.MonthlyFee, true,
                lastMonth.AddDays(m.Id % 10 + 1)))
            .Concat(members.Select(m => m.Id <= 7
                ? new MembershipDue(m.Id, Period(thisMonth), m.MonthlyFee, true,
                    m.Id <= 3 ? monday : today.AddDays(-Math.Min(today.Day - 1, m.Id)))
                : new MembershipDue(m.Id, Period(thisMonth), m.MonthlyFee, false)))
            .ToList();
    }

    private static string Period(DateOnly date) => date.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    // Kopya listeler ve değiştirilemez record'lar, verinin dışarıdan değiştirilmesini önler.
    // Salon
    public IReadOnlyList<Room> GetRooms() { lock (gate) return rooms.ToArray(); }
    public Room? GetRoom(int id) { lock (gate) return rooms.Find(x => x.Id == id); }
    public Room AddRoom(string name)
    {
        lock (gate)
        {
            var room = new Room(nextRoomId++, name);
            rooms.Add(room);
            return room;
        }
    }
    public void UpdateRoom(Room room) { lock (gate) rooms[IndexOf(rooms, x => x.Id == room.Id)] = room; }
    public void DeleteRoom(int id) { lock (gate) rooms.RemoveAt(IndexOf(rooms, x => x.Id == id)); }

    // Eğitmen
    public IReadOnlyList<Trainer> GetTrainers() { lock (gate) return trainers.ToArray(); }
    public Trainer? GetTrainer(int id) { lock (gate) return trainers.Find(x => x.Id == id); }
    public Trainer AddTrainer(string name, decimal hourlyFee)
    {
        lock (gate)
        {
            var trainer = new Trainer(nextTrainerId++, name, hourlyFee);
            trainers.Add(trainer);
            return trainer;
        }
    }
    public void UpdateTrainer(Trainer trainer) { lock (gate) trainers[IndexOf(trainers, x => x.Id == trainer.Id)] = trainer; }
    public void DeleteTrainer(int id) { lock (gate) trainers.RemoveAt(IndexOf(trainers, x => x.Id == id)); }

    // Ders türü
    public IReadOnlyList<LessonType> GetLessonTypes() { lock (gate) return lessonTypes.ToArray(); }
    public LessonType? GetLessonType(int id) { lock (gate) return lessonTypes.Find(x => x.Id == id); }
    public LessonType AddLessonType(string name)
    {
        lock (gate)
        {
            var lessonType = new LessonType(nextLessonTypeId++, name);
            lessonTypes.Add(lessonType);
            return lessonType;
        }
    }
    public void UpdateLessonType(LessonType lessonType)
    {
        lock (gate) lessonTypes[IndexOf(lessonTypes, x => x.Id == lessonType.Id)] = lessonType;
    }
    public void DeleteLessonType(int id) { lock (gate) lessonTypes.RemoveAt(IndexOf(lessonTypes, x => x.Id == id)); }

    // Ders programı
    public IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null)
    {
        lock (gate) return CurrentSessions()
            .Where(x => (!date.HasValue || x.Date == date) && (!roomId.HasValue || x.RoomId == roomId))
            .OrderBy(x => x.Date).ThenBy(x => x.Time).ThenBy(x => x.Id).ToArray();
    }
    public IReadOnlyList<Session> GetSessionsBetween(DateOnly from, DateOnly to)
    {
        lock (gate) return CurrentSessions().Where(x => x.Date >= from && x.Date <= to)
            .OrderBy(x => x.Date).ThenBy(x => x.Time).ThenBy(x => x.Id).ToArray();
    }
    public Session? GetSession(int id) { lock (gate) return CurrentSessions().FirstOrDefault(x => x.Id == id); }
    public Session AddSession(Session session)
    {
        lock (gate)
        {
            var saved = session with { Id = nextSessionId++ };
            sessions.Add(saved);
            return saved;
        }
    }
    public void UpdateSession(Session session) { lock (gate) sessions[IndexOf(sessions, x => x.Id == session.Id)] = session; }
    public void DeleteSession(int id) { lock (gate) sessions.RemoveAt(IndexOf(sessions, x => x.Id == id)); }
    public int CountSessions(int? roomId = null, int? trainerId = null, int? lessonTypeId = null)
    {
        lock (gate) return sessions.Count(x => (!roomId.HasValue || x.RoomId == roomId)
            && (!trainerId.HasValue || x.TrainerId == trainerId)
            && (!lessonTypeId.HasValue || x.LessonTypeId == lessonTypeId));
    }

    // Public demoda örnek oturumların günü her okumada bugüne kaydırılır.
    private IEnumerable<Session> CurrentSessions() => dailyDemoDates
        ? sessions.Select(x => x with { Date = clock.Today.AddDays(x.Date.DayNumber - seedDate.DayNumber) })
        : sessions;

    // Üye ve aylık aidat tutarı
    public IReadOnlyList<Member> GetMembers() { lock (gate) return members.ToArray(); }
    public Member? GetMember(int id) { lock (gate) return members.Find(x => x.Id == id); }
    public Member AddMember(string name)
    {
        lock (gate)
        {
            var member = new Member(nextMemberId++, name, 0);
            members.Add(member);
            return member;
        }
    }
    public void UpdateMemberName(int id, string name)
    {
        lock (gate)
        {
            var index = IndexOf(members, x => x.Id == id);
            members[index] = members[index] with { Name = name };
        }
    }
    public void UpdateMonthlyFee(int id, decimal amount)
    {
        lock (gate)
        {
            var index = IndexOf(members, x => x.Id == id);
            members[index] = members[index] with { MonthlyFee = amount };
        }
    }
    public void DeleteMember(int id)
    {
        lock (gate)
        {
            // Yalnızca bu kimliğe ait kayıtlar silinir; aynı adlı başka üye etkilenmez.
            var index = IndexOf(members, x => x.Id == id);
            enrollments.RemoveAll(x => x.MemberId == id);
            bookings.RemoveAll(x => x.MemberId == id);
            members.RemoveAt(index);
        }
    }

    // Üye ders türü seçimleri
    public IReadOnlyList<Enrollment> GetEnrollments(int memberId)
    {
        lock (gate) return enrollments.Where(x => x.MemberId == memberId).ToArray();
    }
    public void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds)
    {
        lock (gate)
        {
            enrollments.RemoveAll(x => x.MemberId == memberId);
            enrollments.AddRange(lessonTypeIds.Select(id => new Enrollment(memberId, id)));
        }
    }
    public int CountEnrollments(int lessonTypeId) { lock (gate) return enrollments.Count(x => x.LessonTypeId == lessonTypeId); }

    // Üye–oturum kayıtları
    public IReadOnlyList<Booking> GetBookings(int? sessionId = null, int? memberId = null)
    {
        lock (gate) return bookings
            .Where(x => (!sessionId.HasValue || x.SessionId == sessionId) && (!memberId.HasValue || x.MemberId == memberId))
            .OrderBy(x => x.Id).ToArray();
    }
    public Booking? GetBooking(int id) { lock (gate) return bookings.Find(x => x.Id == id); }
    public Booking AddBooking(int sessionId, int memberId)
    {
        lock (gate)
        {
            var booking = new Booking(nextBookingId++, sessionId, memberId);
            bookings.Add(booking);
            return booking;
        }
    }
    public void DeleteBooking(int id) { lock (gate) bookings.RemoveAt(IndexOf(bookings, x => x.Id == id)); }

    // Aylık ödeme kayıtları
    public MembershipDue? GetDue(int memberId, string period)
    {
        lock (gate) return dues.Find(x => x.MemberId == memberId && x.Period == period);
    }
    public IReadOnlyList<MembershipDue> GetDues(string? period = null, int? memberId = null, bool? isPaid = null)
    {
        lock (gate) return dues
            .Where(x => (period is null || x.Period == period) && (!memberId.HasValue || x.MemberId == memberId)
                && (!isPaid.HasValue || x.IsPaid == isPaid))
            .OrderByDescending(x => x.Period).ThenBy(x => x.MemberId).ToArray();
    }
    public void SaveDue(MembershipDue due)
    {
        lock (gate)
        {
            dues.RemoveAll(x => x.MemberId == due.MemberId && x.Period == due.Period);
            dues.Add(due);
        }
    }
    public void DeleteDue(int memberId, string period)
    {
        lock (gate) dues.RemoveAt(IndexOf(dues, x => x.MemberId == memberId && x.Period == period));
    }

    // Raporlar
    public CollectionTotals GetCollectionTotals(DateOnly weekStart, DateOnly weekEnd, DateOnly monthStart, DateOnly monthEnd)
    {
        lock (gate)
        {
            var paid = dues.Where(x => x.IsPaid && x.PaidOn.HasValue).ToArray();
            var pending = dues.Where(x => !x.IsPaid).ToArray();
            return new CollectionTotals(
                paid.Where(x => x.PaidOn >= weekStart && x.PaidOn <= weekEnd).Sum(x => x.Amount),
                paid.Where(x => x.PaidOn >= monthStart && x.PaidOn <= monthEnd).Sum(x => x.Amount),
                pending.Sum(x => x.Amount),
                pending.Length);
        }
    }
    public IReadOnlyList<MonthlyCollection> GetMonthlyCollections(DateOnly from, DateOnly to)
    {
        lock (gate) return dues.Where(x => x.IsPaid && x.PaidOn >= from && x.PaidOn <= to)
            .GroupBy(x => Period(x.PaidOn!.Value))
            .Select(g => new MonthlyCollection(g.Key, g.Sum(x => x.Amount)))
            .OrderBy(x => x.Month).ToArray();
    }

    // Kayıt yoksa servis zaten 404 verir; buraya ulaşırsa yine de anlaşılır hata döner.
    private static int IndexOf<T>(List<T> list, Predicate<T> match)
    {
        var index = list.FindIndex(match);
        return index >= 0 ? index : throw new KeyNotFoundException("Kayıt bulunamadı.");
    }
}
