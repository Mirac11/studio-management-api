# Tını Müzik Stüdyosu — Studio Management API

**Miraç Türkoğlu** · İnternet Programcılığı I ve Yazılım Mimarisi ortak projesi

Tını Müzik Stüdyosu; piyano, gitar, davul, şan ve bağlama dersleri veren bir müzik okuludur.
Bu API, stüdyo yöneticisinin kullandığı React panelinin (`studio-management-ui`) arka ucudur:
odaları, eğitmenleri, ders türlerini, haftalık ders programını, üyeleri, üye–oturum kayıtlarını,
aylık aidatları ve tahsilat raporunu yönetir. Veriler kendi **Supabase PostgreSQL** veritabanımda
`studio` şemasında saklanır. React, Supabase'e doğrudan değil, yalnızca bu API üzerinden erişir.

| Repo | Bağlantı |
|---|---|
| Bu API | `Mirac11/studio-management-api` (dal: `developer`) |
| React arayüzü | `Mirac11/studio-management-ui` (dal: `developer`) |
| Başlangıç API reposu | [goncakoprulu/studio-management-api](https://github.com/goncakoprulu/studio-management-api) |

```text
React (localhost:5173) ──fetch──► API (localhost:5050) ──Npgsql/SSL──► Supabase PostgreSQL (studio şeması)
                                  Controller → Service → Repository
```

## Çalıştırma

Ön koşul: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Proje klasöründe:

```sh
dotnet restore --locked-mode
dotnet build --no-restore
dotnet run --no-build --launch-profile postgres   # Supabase (kalıcı veri)
dotnet run --no-build --launch-profile http       # Bellek (Memory) modu, veritabanı gerekmez
```

API: **http://localhost:5050** — Swagger: **http://localhost:5050/swagger/index.html**.
`postgres` profili `Storage__Provider=Postgres` ortam değişkenini ayarlar; bağlantı kurulmamışsa
API anlaşılır bir hatayla durur, sessizce bellek moduna geçmez. `http` profili başlangıç reposundaki
gibi bellek modudur; yeniden başlatınca değişiklikler sıfırlanır.

Sonra React panelini çalıştırın (`studio-management-ui` reposunda `npm install`, `npm run dev`).
Vite'ın varsayılan adresi `http://localhost:5173`, `appsettings.json` → `Cors:AllowedOrigins` içinde izinlidir.

## Supabase bağlantısı nasıl ayarlanır

1. Supabase'de boş bir proje açın (bu projede: `tini-studio`, bölge Frankfurt `eu-central-1`).
2. **SQL Editor**'da önce `database/01_schema.sql`, sonra `database/02_seed.sql` dosyasının içeriğini çalıştırın.
   İlki `studio` şemasını, 8 tabloyu, ilişkileri, RLS'i ve yalnızca gereken yetkilere sahip `studio_backend`
   rolünü kurar. İkincisi Tını örnek verisini ekler (3 oda, 5 eğitmen, 7 ders türü, 11 üye, iki haftalık program).
3. Bağlantıyı bu bilgisayara kaydedin (Mac terminali, proje klasöründe):

   ```sh
   bash scripts/supabase-baglanti-kur.sh <project-ref> <session-pooler-host>
   # bu proje: bash scripts/supabase-baglanti-kur.sh kgulmminubehcetvahvh aws-1-eu-central-1.pooler.supabase.com
   ```

   Betik `studio_backend` için rastgele bir parola üretir, bağlantı dizesini yalnızca **dotnet user-secrets**'e
   yazar ve parolayı atayan `ALTER ROLE ...` komutunu panoya kopyalar. Bu komutu SQL Editor'a yapıştırıp
   **Run**'a basın. Parola ekrana, repoya veya `appsettings.json`'a yazılmaz.
4. `dotnet run --launch-profile postgres` ile başlatın. Başlangıçta `CheckConnection()` sekiz tabloyu kontrol eder.

Bağlantı notları: Supabase'in doğrudan adresi (`db.<ref>.supabase.co`) yalnızca IPv6 verdiği için
IPv4 ev ağlarında **Session pooler** kullanılır (kullanıcı adı `studio_backend.<project-ref>`, port 5432).
Bağlantı `SSL Mode=VerifyFull` ile kurulur; sunucu sertifikası repodaki Supabase kök sertifikasıyla
(`database/supabase-ca-2021.crt`, "Supabase Root 2021 CA") doğrulanır. Doğrulama kapatılmaz.
Windows'ta betik yerine README'nin başlangıç sürümündeki `dotnet user-secrets set` komutu kullanılabilir.

## Mimari: Controller → Service → Repository

| Katman | Görevi | Örnek: salon silme |
|---|---|---|
| `Controllers/` | HTTP isteğini alır, servisi çağırır, HTTP durum kodunu döndürür | `RoomsController.Delete` → `204 No Content` |
| `Services/` | İş kuralını uygular, doğrular, hata türünü seçer | `RoomService.Delete`: salonda oturum varsa `ConflictException` |
| `Repositories/` | Yalnızca veri okur/yazar (SQL) | `PostgresStudioRepository.CountSessions`, `DeleteRoom` |
| `Controllers/ApiExceptionFilter.cs` | Hataları HTTP yanıtına çevirir | `ValidationException`→400, `KeyNotFoundException`→404, `ConflictException`→409 |

`IStudioRepository` ortak sözleşmedir: `MockStudioRepository` bellekle, `PostgresStudioRepository`
Supabase ile çalışır. Servisler verinin nereden geldiğini bilmez. `Program.cs`, `Storage:Provider`
ayarına göre hangisinin kullanılacağını seçer.

**Örnek akış (sunumda canlı gösterilen):** React'te Salonlar sayfasında *Sil* →
`DELETE /api/rooms/deleteRoom/1` → `RoomsController.Delete` → `RoomService.Delete` →
`repository.CountSessions(roomId: 1)` = 24 → `ConflictException` → **409**
`"Piyano Odası salonunda 24 oturum var. Silmeden önce bu oturumları başka bir salona taşıyın veya silin."`
React bu mesajı kırmızı uyarı olarak gösterir. Oturumu olmayan salonda aynı istek 204 döner ve satır
Supabase'deki `studio.rooms` tablosundan silinir.

## Uç noktalar

✚ = bu projede eklendi, ✎ = başlangıçtan gelip değiştirildi, diğerleri başlangıç reposundan aynen gelir.

| Alan | Metot ve yol | Not |
|---|---|---|
| Özet | GET `/api/dashboard/getDashboardSummary` | `{"rooms":3,"members":11,"trainers":5}` |
| Salonlar | GET `/api/rooms/getRooms` · ✚ GET `getRoomById/{id}` · ✚ POST `createRoom` · ✚ PUT `updateRoom/{id}` · ✚ DELETE `deleteRoom/{id}` | Oturumu olan salon silinmez (409); aynı adlı ikinci salon açılmaz (409) |
| Eğitmenler | ✎ GET `/api/trainers/getTrainers` (+`hourlyFee`) · ✚ `getTrainerById`, `createTrainer`, `updateTrainer/{id}`, `deleteTrainer/{id}` · GET/PUT `getTrainerFee`/`updateTrainerFee/{id}` | Oturumu olan eğitmen silinmez (409) |
| Ders türleri | GET `/api/lesson-types/getLessonTypes` · ✚ `getLessonTypeById`, `createLessonType`, `updateLessonType/{id}`, `deleteLessonType/{id}` | Programda veya üye seçiminde kullanılan tür silinmez (409) |
| Ders programı | GET `getTodaySessions`, `getSessions?date=&roomId=`, `getSessionById/{id}` · ✚ GET `getWeekSessions?date=` · ✎ POST `createSession`, PUT `updateSession/{id}` · ✚ DELETE `deleteSession/{id}` | Aynı saatte aynı oda/eğitmen çakışması 409; kayıtlı üyesi olan oturum silinmez (409) |
| Üyeler | ✎ GET `/api/members/getMembers` (+`monthlyFee`), `getMemberById/{id}`, POST `createMember`, PUT `updateMember/{id}` · ✚ DELETE `deleteMember/{id}` | Kimlikle silinir; aidat kaydı olan üye silinmez (409) |
| Üyenin ders türleri | GET/PUT `getMemberLessons/{id}` / `updateMemberLessons/{id}` | Başlangıçtan |
| ✚ Ders kayıtları | GET `/api/bookings/getSessionBookings/{sessionId}`, `getMemberBookings/{memberId}` · POST `createBooking` · DELETE `deleteBooking/{id}` | Yalnızca kayıt satırı silinir, üye ve oturum kalır |
| Aidat tanımı | GET/PUT `getMemberMonthlyFee/{id}`, `getMemberDue/{id}/{period}`, `updateMemberDue/{id}/{period}` | ✎ yanıta `paidOn` eklendi |
| ✚ Aidatlar | GET `/api/dues/getDues?period=&status=paid\|pending\|all` · POST `createDue` · PUT `updateDueStatus/{memberId}/{period}` · DELETE `deleteDue/{memberId}/{period}` | Ödendi yapılınca `paidOn` = bugün |
| ✚ Raporlar | GET `/api/reports/getCollectionReport?date=` | Haftalık/aylık tahsilat, bekleyen aidat, son 6 ay |

Her isteğin açıklaması, kuralı ve hata kodlarının anlamı Swagger'da (http://localhost:5050/swagger) da yazar.

Örnek gövdeler: `{"name":"Kayıt Odası"}` · `{"name":"Zeynep","hourlyFee":500}` ·
`{"date":"2026-12-24","time":"21.30","lessonTypeId":2,"roomId":1,"trainerId":5}` ·
`{"sessionId":10,"memberId":3}` · `{"memberId":3,"period":"2026-12","amount":1000}` · `{"isPaid":true}`.

## Başlangıçtan gelenler, değiştirdiklerim, eklediklerim

**Hazır gelen (başlangıç reposu, yeniden yazılmadı):** Controller/Service/Repository yapısı,
`Program.cs` (Memory/Postgres seçimi, CORS, public demo sınırı, Swagger), üye ekleme/listeleme/güncelleme,
üye ders türü seçimleri, aylık aidat tanımı ve dönem kaydı, eğitmen ücreti okuma/güncelleme, oturum
ekleme/güncelleme/listeleme, `ApiExceptionFilter`, Dockerfile ve `scripts/verify-*.ps1`.

**Değiştirdiklerim:**
- Örnek veri: pilates verisi yerine Tını Müzik Stüdyosu (`MockStudioRepository`, `02_seed.sql`). Oturumlar
  tek gün yerine bu hafta ve gelecek hafta için oluşur; sunum hangi gün yapılırsa yapılsın program dolu görünür.
- `SessionService.ToDto`: her oturum için ayrı ayrı ders/salon/eğitmen okumak yerine liste başına bir kez
  okuyup sözlükten eşleştiren `ToDtos` (Supabase'e giden sorgu sayısı oturum sayısından bağımsız: 3).
- `UpdateTrainer` artık adı da günceller; `getTrainers` ve `getMembers` yanıtlarına ücret alanı eklendi.
- `ApiExceptionFilter`: 409 Conflict eklendi; servis kontrolünü atlayan yabancı anahtar/benzersizlik
  ihlali de 409'a çevrilir (veritabanı ikinci güvence).
- Swagger: `Program.cs` içinde başlık/açıklama ve XML yorumları bağlandı, `.csproj` XML belge dosyası üretir.
  Her controller ve istek `///` yorumlarıyla Türkçe açıklanır: yolun yanında özet, açılınca kural ve örnek gövde,
  Responses bölümünde 400/404/409'un bu istekte ne anlama geldiği.
- CORS'a `DELETE` metodu eklendi. Para/ad/dönem kuralları `InputRules` içinde toplandı.
- `01_schema.sql`: yeni tablo, sütun, indeks ve yetkiler (aşağıda).

**Eklediklerim:**
- Salon, eğitmen ve ders türü için ekleme/güncelleme/silme; üye ve oturum silme.
- Silme korumaları (`ConflictException` → 409, nedeni Türkçe mesajda).
- Üye–oturum kayıtları: `Booking` modeli, `studio.bookings` tablosu, `BookingService`, `BookingsController`.
- Aidat yönetimi: `DuesController` ve `MembershipFeeService` içine listeleme/ekleme/durum/silme metotları,
  `membership_dues.paid_on` sütunu.
- Raporlar: `ReportService`, `ReportsController`, repository'de `GetCollectionTotals` ve `GetMonthlyCollections`.
- Oturum çakışma kontrolü ve haftalık takvim uç noktası (isteğe bağlı ek özellik).
- Supabase kurulum betiği, kök sertifika ve `postgres` çalıştırma profili.

## Alınan kararlar

- **Silme koruması iki katmanlı:** Servis önce bağlı kayıtları sayar (`CountSessions`, `CountEnrollments`,
  `GetBookings`, `GetDues`) ve nedenini söyleyen 409 döner. Veritabanındaki yabancı anahtarlar
  `ON DELETE` kuralı olmadan tanımlı olduğu için servis atlansa bile Supabase silmeyi reddeder.
- **Üye silme:** Kimlikle (`WHERE id = @id`) yapılır; aynı adlı başka üye etkilenmez. Ders seçimleri ve
  oturum kayıtları yalnızca bağlantı olduğu için üyeyle birlikte **tek transaction'da** silinir. Aidat
  kaydı olan üye silinmez: ödeme geçmişi sessizce kaybolup raporu değiştirmesin.
- **Ders kaydı silme:** Yalnızca `studio.bookings` satırı silinir; üye, oturum, aidat ve diğer kayıtlar kalır.
- **Rapor yöntemi (performans/efor):** Toplamlar API'de satır satır toplanmaz. `GetCollectionTotals`, dört
  değeri tek SQL sorgusunda `SUM(...) FILTER (WHERE ...)` ile veritabanında hesaplar; API'ye yalnızca dört
  sayı gelir. Son altı ay için tek bir `GROUP BY` sorgusu çalışır. `paid_on` için kısmi indeks
  (`WHERE is_paid`) tarih aralığı sorgusunu hızlandırır. Ayrı bir özet tablosu tutulmadı; veri gerçek
  kayıtlardan her istekte hesaplandığı için tutarsızlık riski yoktur ve bu ölçekte (yüzlerce aidat) yeterince hızlıdır.
- **Tahsilat tanımı:** Tahsilat = ödendi işaretli aidatların tutarı, tahsilat gününe (`paid_on`) göre.
  Bekleyen aidat hiçbir zaman tahsilata eklenmez. Örnek: biri ödenmiş, biri bekleyen iki 1.000 TL aidatta
  tahsilat 1.000 TL, bekleyen 1.000 TL görünür. Hafta Pazartesi başlar, saat dilimi `Europe/Istanbul`.
- **Doğrulama iki yerde:** DTO'daki `[Required]`, `[StringLength]`, `[Range]`, `[RegularExpression]` boş veya
  hatalı gövdeyi 400 ile reddeder; servis (`InputRules`) yalnızca boşluktan oluşan adı ve hatalı dönemi de yakalar.
  React aynı kuralları formda önceden gösterir ama API'nin kontrolüne güvenir.

## Doğrulama

- **Swagger:** `DELETE /api/rooms/deleteRoom/1` → 409 ve mesaj; `POST /api/rooms/createRoom` `{"name":" "}` → 400.
- **Supabase:** Table Editor → şema `studio` → ilgili tablo; ya da SQL Editor'da
  `select * from studio.members order by id desc limit 5;`. API'yi kapatıp yeniden başlatınca kayıt durur.
- `scripts/verify-api.ps1` başlangıç reposunun testidir ve başlangıç örnek verisini (Salon 1, Reformer)
  bekler; Tını verisiyle güncellenmedi.

## Sık takılınan yerler

- `dotnet` bulunamıyor: SDK 10 kurun (`~/.dotnet/dotnet` ile de çalıştırılabilir).
- 5050 kullanımda: açık API'yi `Ctrl+C` ile kapatın.
- "PostgreSQL bağlantısı/şeması doğrulanamadı": betiği çalıştırıp `ALTER ROLE` komutunu SQL Editor'da çalıştırdığınızdan emin olun.
- React ağ hatası: API açık mı, React 5173'te mi çalışıyor (CORS)?
- 400: `title`, `detail` veya `errors` alanını okuyun. Saat `17.00`, tarih `yyyy-MM-dd`, dönem `yyyy-MM`.
- 409: işlem mevcut kayıtlarla çelişiyor; `detail` ne yapılması gerektiğini söyler.

Başlangıç reposundaki Render/Docker public demo ayarları değiştirilmedi (yalnızca iki okuma uç noktası açıktır).
