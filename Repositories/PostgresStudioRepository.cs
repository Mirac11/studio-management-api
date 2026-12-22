using Npgsql;
using StudioManagement.Models;

namespace StudioManagement.Repositories;

// Kayıtları kalıcı saklamak için aynı veri işlemlerini PostgreSQL’de (Supabase) yürütür.
// Aynı sözleşme ve modeller: Controller / Service / DTO katmanları değişmez.
public class PostgresStudioRepository(NpgsqlDataSource dataSource) : IStudioRepository
{
    public void CheckConnection()
    {
        using var command = dataSource.CreateCommand("""
            SELECT id, name FROM studio.rooms LIMIT 0;
            SELECT id, name, hourly_fee FROM studio.trainers LIMIT 0;
            SELECT id, name FROM studio.lesson_types LIMIT 0;
            SELECT id, session_date, start_time, lesson_type_id, room_id, trainer_id FROM studio.sessions LIMIT 0;
            SELECT id, name, monthly_fee FROM studio.members LIMIT 0;
            SELECT member_id, lesson_type_id FROM studio.enrollments LIMIT 0;
            SELECT id, session_id, member_id FROM studio.bookings LIMIT 0;
            SELECT member_id, period, amount, is_paid, paid_on FROM studio.membership_dues LIMIT 0;
            """);
        command.ExecuteNonQuery();
    }

    // Salon
    public IReadOnlyList<Room> GetRooms() => Query("SELECT id, name FROM studio.rooms ORDER BY id", ReadRoom);
    public Room? GetRoom(int id) => Query("SELECT id, name FROM studio.rooms WHERE id = @id", ReadRoom, ("id", id)).SingleOrDefault();
    public Room AddRoom(string name) => Query("INSERT INTO studio.rooms (name) VALUES (@name) RETURNING id, name",
        ReadRoom, ("name", name)).Single();
    public void UpdateRoom(Room room) => Execute("UPDATE studio.rooms SET name = @name WHERE id = @id",
        ("name", room.Name), ("id", room.Id));
    public void DeleteRoom(int id) => Execute("DELETE FROM studio.rooms WHERE id = @id", ("id", id));

    // Eğitmen
    public IReadOnlyList<Trainer> GetTrainers() => Query("SELECT id, name, hourly_fee FROM studio.trainers ORDER BY id", ReadTrainer);
    public Trainer? GetTrainer(int id) => Query("SELECT id, name, hourly_fee FROM studio.trainers WHERE id = @id",
        ReadTrainer, ("id", id)).SingleOrDefault();
    public Trainer AddTrainer(string name, decimal hourlyFee) => Query("""
        INSERT INTO studio.trainers (name, hourly_fee) VALUES (@name, @fee) RETURNING id, name, hourly_fee
        """, ReadTrainer, ("name", name), ("fee", hourlyFee)).Single();
    public void UpdateTrainer(Trainer trainer) => Execute("UPDATE studio.trainers SET name = @name, hourly_fee = @fee WHERE id = @id",
        ("name", trainer.Name), ("fee", trainer.HourlyFee), ("id", trainer.Id));
    public void DeleteTrainer(int id) => Execute("DELETE FROM studio.trainers WHERE id = @id", ("id", id));

    // Ders türü
    public IReadOnlyList<LessonType> GetLessonTypes() => Query("SELECT id, name FROM studio.lesson_types ORDER BY id", ReadLessonType);
    public LessonType? GetLessonType(int id) => Query("SELECT id, name FROM studio.lesson_types WHERE id = @id",
        ReadLessonType, ("id", id)).SingleOrDefault();
    public LessonType AddLessonType(string name) => Query("INSERT INTO studio.lesson_types (name) VALUES (@name) RETURNING id, name",
        ReadLessonType, ("name", name)).Single();
    public void UpdateLessonType(LessonType lessonType) => Execute("UPDATE studio.lesson_types SET name = @name WHERE id = @id",
        ("name", lessonType.Name), ("id", lessonType.Id));
    public void DeleteLessonType(int id) => Execute("DELETE FROM studio.lesson_types WHERE id = @id", ("id", id));

    // Ders programı
    private const string SessionColumns = "id, session_date, start_time, lesson_type_id, room_id, trainer_id";

    public IReadOnlyList<Session> GetSessions(DateOnly? date = null, int? roomId = null)
    {
        var sql = $"SELECT {SessionColumns} FROM studio.sessions WHERE true";
        var parameters = new List<(string, object)>();
        if (date.HasValue) { sql += " AND session_date = @date"; parameters.Add(("date", date.Value)); }
        if (roomId.HasValue) { sql += " AND room_id = @room"; parameters.Add(("room", roomId.Value)); }
        return Query(sql + " ORDER BY session_date, start_time, id", ReadSession, parameters.ToArray());
    }
    public IReadOnlyList<Session> GetSessionsBetween(DateOnly from, DateOnly to) => Query($"""
        SELECT {SessionColumns} FROM studio.sessions
        WHERE session_date BETWEEN @from AND @to ORDER BY session_date, start_time, id
        """, ReadSession, ("from", from), ("to", to));
    public Session? GetSession(int id) => Query($"SELECT {SessionColumns} FROM studio.sessions WHERE id = @id",
        ReadSession, ("id", id)).SingleOrDefault();
    public Session AddSession(Session session) => Query($"""
        INSERT INTO studio.sessions (session_date, start_time, lesson_type_id, room_id, trainer_id)
        VALUES (@date, @time, @lesson, @room, @trainer)
        RETURNING {SessionColumns}
        """, ReadSession, ("date", session.Date), ("time", session.Time), ("lesson", session.LessonTypeId),
        ("room", session.RoomId), ("trainer", session.TrainerId)).Single();
    public void UpdateSession(Session session) => Execute("""
        UPDATE studio.sessions SET session_date = @date, start_time = @time,
        lesson_type_id = @lesson, room_id = @room, trainer_id = @trainer WHERE id = @id
        """, ("date", session.Date), ("time", session.Time), ("lesson", session.LessonTypeId),
        ("room", session.RoomId), ("trainer", session.TrainerId), ("id", session.Id));
    public void DeleteSession(int id) => Execute("DELETE FROM studio.sessions WHERE id = @id", ("id", id));
    public int CountSessions(int? roomId = null, int? trainerId = null, int? lessonTypeId = null) => Query("""
        SELECT count(*)::int FROM studio.sessions
        WHERE (@room::int IS NULL OR room_id = @room)
          AND (@trainer::int IS NULL OR trainer_id = @trainer)
          AND (@lesson::int IS NULL OR lesson_type_id = @lesson)
        """, row => row.GetInt32(0), ("room", (object?)roomId ?? DBNull.Value),
        ("trainer", (object?)trainerId ?? DBNull.Value), ("lesson", (object?)lessonTypeId ?? DBNull.Value)).Single();

    // Üye ve aylık aidat tutarı
    public IReadOnlyList<Member> GetMembers() => Query("SELECT id, name, monthly_fee FROM studio.members ORDER BY id", ReadMember);
    public Member? GetMember(int id) => Query("SELECT id, name, monthly_fee FROM studio.members WHERE id = @id",
        ReadMember, ("id", id)).SingleOrDefault();
    public Member AddMember(string name) => Query("""
        INSERT INTO studio.members (name, monthly_fee) VALUES (@name, 0)
        RETURNING id, name, monthly_fee
        """, ReadMember, ("name", name)).Single();
    public void UpdateMemberName(int id, string name) => Execute("UPDATE studio.members SET name = @name WHERE id = @id",
        ("name", name), ("id", id));
    public void UpdateMonthlyFee(int id, decimal amount) => Execute("UPDATE studio.members SET monthly_fee = @amount WHERE id = @id",
        ("amount", amount), ("id", id));
    public void DeleteMember(int id)
    {
        // Üç silme tek transaction'dadır: biri başarısız olursa hiçbiri kalıcı olmaz.
        // WHERE id = @id sayesinde aynı adlı başka üye etkilenmez.
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        RunInTransaction(connection, transaction, "DELETE FROM studio.enrollments WHERE member_id = @id", id);
        RunInTransaction(connection, transaction, "DELETE FROM studio.bookings WHERE member_id = @id", id);
        if (RunInTransaction(connection, transaction, "DELETE FROM studio.members WHERE id = @id", id) == 0)
            throw new KeyNotFoundException("Üye bulunamadı.");
        transaction.Commit();
    }

    // Üye ders türü seçimleri
    public IReadOnlyList<Enrollment> GetEnrollments(int memberId) => Query("""
        SELECT member_id, lesson_type_id FROM studio.enrollments WHERE member_id = @id ORDER BY lesson_type_id
        """, row => new Enrollment(row.GetInt32(0), row.GetInt32(1)), ("id", memberId));
    public void ReplaceEnrollments(int memberId, IReadOnlyList<int> lessonTypeIds)
    {
        using var connection = dataSource.OpenConnection();
        using var transaction = connection.BeginTransaction();
        // Aynı üyenin iki eşzamanlı değişikliği birbirinin derslerini karıştırmaz.
        using var memberLock = new NpgsqlCommand("SELECT id FROM studio.members WHERE id = @id FOR UPDATE", connection, transaction);
        memberLock.Parameters.AddWithValue("id", memberId);
        if (memberLock.ExecuteScalar() is null) throw new KeyNotFoundException("Üye bulunamadı.");
        RunInTransaction(connection, transaction, "DELETE FROM studio.enrollments WHERE member_id = @id", memberId);
        foreach (var lessonId in lessonTypeIds)
        {
            using var insert = new NpgsqlCommand("INSERT INTO studio.enrollments (member_id, lesson_type_id) VALUES (@member, @lesson)", connection, transaction);
            insert.Parameters.AddWithValue("member", memberId);
            insert.Parameters.AddWithValue("lesson", lessonId);
            insert.ExecuteNonQuery();
        }
        transaction.Commit();
    }
    public int CountEnrollments(int lessonTypeId) => Query("SELECT count(*)::int FROM studio.enrollments WHERE lesson_type_id = @id",
        row => row.GetInt32(0), ("id", lessonTypeId)).Single();

    // Üye–oturum kayıtları
    public IReadOnlyList<Booking> GetBookings(int? sessionId = null, int? memberId = null) => Query("""
        SELECT id, session_id, member_id FROM studio.bookings
        WHERE (@session::int IS NULL OR session_id = @session) AND (@member::int IS NULL OR member_id = @member)
        ORDER BY id
        """, ReadBooking, ("session", (object?)sessionId ?? DBNull.Value), ("member", (object?)memberId ?? DBNull.Value));
    public Booking? GetBooking(int id) => Query("SELECT id, session_id, member_id FROM studio.bookings WHERE id = @id",
        ReadBooking, ("id", id)).SingleOrDefault();
    public Booking AddBooking(int sessionId, int memberId) => Query("""
        INSERT INTO studio.bookings (session_id, member_id) VALUES (@session, @member)
        RETURNING id, session_id, member_id
        """, ReadBooking, ("session", sessionId), ("member", memberId)).Single();
    // Yalnızca kayıt satırı silinir; üye ve oturum kayıtları yerinde kalır.
    public void DeleteBooking(int id) => Execute("DELETE FROM studio.bookings WHERE id = @id", ("id", id));

    // Aylık ödeme kayıtları
    private const string DueColumns = "member_id, period, amount, is_paid, paid_on";

    public MembershipDue? GetDue(int memberId, string period) => Query($"""
        SELECT {DueColumns} FROM studio.membership_dues WHERE member_id = @id AND period = @period
        """, ReadDue, ("id", memberId), ("period", period)).SingleOrDefault();
    public IReadOnlyList<MembershipDue> GetDues(string? period = null, int? memberId = null, bool? isPaid = null) => Query($"""
        SELECT {DueColumns} FROM studio.membership_dues
        WHERE (@period::text IS NULL OR period = @period)
          AND (@member::int IS NULL OR member_id = @member)
          AND (@paid::boolean IS NULL OR is_paid = @paid)
        ORDER BY period DESC, member_id
        """, ReadDue, ("period", (object?)period ?? DBNull.Value), ("member", (object?)memberId ?? DBNull.Value),
        ("paid", (object?)isPaid ?? DBNull.Value));
    public void SaveDue(MembershipDue due) => Execute("""
        INSERT INTO studio.membership_dues (member_id, period, amount, is_paid, paid_on)
        VALUES (@id, @period, @amount, @paid, @paidOn)
        ON CONFLICT (member_id, period) DO UPDATE
        SET amount = EXCLUDED.amount, is_paid = EXCLUDED.is_paid, paid_on = EXCLUDED.paid_on
        """, ("id", due.MemberId), ("period", due.Period), ("amount", due.Amount), ("paid", due.IsPaid),
        ("paidOn", (object?)due.PaidOn ?? DBNull.Value));
    public void DeleteDue(int memberId, string period) => Execute(
        "DELETE FROM studio.membership_dues WHERE member_id = @id AND period = @period", ("id", memberId), ("period", period));

    // Raporlar: SUM ... FILTER ile dört toplam tek sorguda, veritabanında hesaplanır.
    // Satırlar API'ye taşınmadığı için kayıt sayısı artsa da yanıt küçük kalır.
    public CollectionTotals GetCollectionTotals(DateOnly weekStart, DateOnly weekEnd, DateOnly monthStart, DateOnly monthEnd) => Query("""
        SELECT
            coalesce(sum(amount) FILTER (WHERE is_paid AND paid_on BETWEEN @weekStart AND @weekEnd), 0),
            coalesce(sum(amount) FILTER (WHERE is_paid AND paid_on BETWEEN @monthStart AND @monthEnd), 0),
            coalesce(sum(amount) FILTER (WHERE NOT is_paid), 0),
            (count(*) FILTER (WHERE NOT is_paid))::int
        FROM studio.membership_dues
        """, row => new CollectionTotals(row.GetDecimal(0), row.GetDecimal(1), row.GetDecimal(2), row.GetInt32(3)),
        ("weekStart", weekStart), ("weekEnd", weekEnd), ("monthStart", monthStart), ("monthEnd", monthEnd)).Single();
    public IReadOnlyList<MonthlyCollection> GetMonthlyCollections(DateOnly from, DateOnly to) => Query("""
        SELECT to_char(paid_on, 'YYYY-MM') AS month, sum(amount)
        FROM studio.membership_dues
        WHERE is_paid AND paid_on BETWEEN @from AND @to
        GROUP BY month ORDER BY month
        """, row => new MonthlyCollection(row.GetString(0), row.GetDecimal(1)), ("from", from), ("to", to));

    private List<T> Query<T>(string sql, Func<NpgsqlDataReader, T> map, params (string Name, object Value)[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        using var reader = command.ExecuteReader();
        var results = new List<T>();
        while (reader.Read()) results.Add(map(reader));
        return results;
    }
    private void Execute(string sql, params (string Name, object Value)[] parameters)
    {
        using var command = CreateCommand(sql, parameters);
        if (command.ExecuteNonQuery() == 0) throw new KeyNotFoundException("Kayıt bulunamadı.");
    }
    private static int RunInTransaction(NpgsqlConnection connection, NpgsqlTransaction transaction, string sql, int id)
    {
        using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("id", id);
        return command.ExecuteNonQuery();
    }
    private NpgsqlCommand CreateCommand(string sql, (string Name, object Value)[] parameters)
    {
        var command = dataSource.CreateCommand(sql);
        foreach (var parameter in parameters) command.Parameters.AddWithValue(parameter.Name, parameter.Value);
        return command;
    }
    private static Room ReadRoom(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1));
    private static LessonType ReadLessonType(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1));
    private static Trainer ReadTrainer(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2));
    private static Member ReadMember(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2));
    private static Booking ReadBooking(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetInt32(1), row.GetInt32(2));
    private static MembershipDue ReadDue(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetString(1), row.GetDecimal(2),
        row.GetBoolean(3), row.IsDBNull(4) ? null : row.GetFieldValue<DateOnly>(4));
    private static Session ReadSession(NpgsqlDataReader row) => new(row.GetInt32(0), row.GetFieldValue<DateOnly>(1),
        row.GetFieldValue<TimeOnly>(2), row.GetInt32(3), row.GetInt32(4), row.GetInt32(5));
}
