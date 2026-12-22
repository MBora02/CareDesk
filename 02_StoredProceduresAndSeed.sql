-- İşlemlerin CareDeskDb veritabanında yapılacağını seçiyoruz.
USE CareDeskDb;
GO

-- ============================================================================
-- 1. STORED PROCEDURE: Poliklinik Yoğunluk ve Randevu İstatistik Raporu
-- ============================================================================
-- CREATE OR ALTER: Prosedür yoksa oluşturur, varsa hata vermeden günceller.
CREATE OR ALTER PROCEDURE dbo.sp_GetDepartmentDensityReport
    -- İsteğe bağlı tarih filtre parametreleri. '= NULL' sayesinde parametre verilmezse tüm zamanları getirir.
    @StartDate DATE = NULL,
    @EndDate   DATE = NULL
AS
BEGIN
    -- SET NOCOUNT ON: SQL Server'ın her adım sonrası gönderdiği "(4 rows affected)" gibi
    -- gereksiz bilgi mesajlarını kapatır; ağ trafiğini ve Dapper/ADO.NET okuma yükünü azaltır.
    SET NOCOUNT ON;

    SELECT
        -- Sütun isimleri (AS ...) C#'taki DepartmentDensityReport sınıfının property isimleriyle BİREBİR aynı olmalıdır!
        dep.Id                                                         AS DepartmentId,
        dep.Name                                                       AS DepartmentName,

        -- COUNT(DISTINCT doc.Id): Aynı doktorun birden fazla randevusu olsa bile o doktoru yalnızca 1 kez sayar.
        COUNT(DISTINCT doc.Id)                                         AS ActiveDoctorCount,

        -- COUNT(app.Id): NULL olmayan randevu Id'lerini sayar (randevusu olmayan poliklinikte 0 döner).
        COUNT(app.Id)                                                  AS TotalAppointments,

        -- Koşullu Toplama: Sadece Status = 1 (Scheduled / Planlandı) olan satırlar için 1, diğerleri için 0 toplar.
        SUM(CASE WHEN app.Status = 1 THEN 1 ELSE 0 END)                AS ScheduledAppointments,

        -- Sadece Status = 2 (Completed / Tamamlandı) olan randevuları sayar.
        SUM(CASE WHEN app.Status = 2 THEN 1 ELSE 0 END)                AS CompletedAppointments,

        -- Sadece Status = 3 (Cancelled / İptal) olan randevuları sayar.
        SUM(CASE WHEN app.Status = 3 THEN 1 ELSE 0 END)                AS CancelledAppointments,

        -- Tamamlanma Oranı (%) hesabı:
        -- 100.0 (ondalıklı) ile çarpıyoruz çünkü SQL'de tamsayı/tamsayı bölmesi virgülden sonrasını atar!
        -- WHEN COUNT(app.Id) = 0 THEN 0: Sıfıra bölme (Divide by Zero) hatasını engeller.
        -- CAST(... AS DECIMAL(5, 2)): Sonucu örn. 66.67 formatında C# decimal tipine tam uyumlu döndürür.
        CAST(
            CASE
                WHEN COUNT(app.Id) = 0 THEN 0
                ELSE (SUM(CASE WHEN app.Status = 2 THEN 1 ELSE 0 END) * 100.0) / COUNT(app.Id)
            END
            AS DECIMAL(5, 2)
        )                                                              AS CompletionRate
    FROM dbo.Departments AS dep
    -- LEFT JOIN: Aktif doktoru olmasa bile poliklinik satırı raporda görünmeye devam eder.
    LEFT JOIN dbo.Doctors AS doc
        ON doc.DepartmentId = dep.Id
        AND doc.IsActive = 1
    -- LEFT JOIN: Doktorun randevusu olmasa bile poliklinik ve doktor sayısı korunur.
    -- Tarih filtreleri ON içine yazılır; WHERE içine yazılsaydı randevusuz poliklinikler elenirdi!
    LEFT JOIN dbo.Appointments AS app
        ON app.DoctorId = doc.Id
        AND app.IsActive = 1
        AND (@StartDate IS NULL OR app.AppointmentDate >= @StartDate)
        AND (@EndDate   IS NULL OR app.AppointmentDate <= @EndDate)
    -- Sadece aktif poliklinikleri rapora dahil ediyoruz (Soft Delete kuralı).
    WHERE dep.IsActive = 1
    -- GROUP BY: Sayım (COUNT/SUM) işlemlerinin hangi poliklinik bazında gruplanacağını belirtir.
    GROUP BY dep.Id, dep.Name
    -- En yoğun (en çok randevulu) poliklinik en üstte görünecek şekilde sıralar.
    ORDER BY TotalAppointments DESC, dep.Name ASC;
END
GO

-- ============================================================================
-- 2. SEED DATA (Başlangıç / Örnek Verileri)
-- ============================================================================

-- 2.1 Poliklinikler (Eğer tablo boşsa ekle — Idempotent koruma)
IF NOT EXISTS (SELECT 1 FROM dbo.Departments)
BEGIN
    INSERT INTO dbo.Departments (Name, Description)
    VALUES
        (N'Kardiyoloji',              N'Kalp ve damar hastalıkları tanı ve tedavisi'),
        (N'Dahiliye',                 N'İç hastalıkları genel muayene ve takibi'),
        (N'Göz Hastalıkları',         N'Göz muayenesi ve görme bozuklukları'),
        (N'Ortopedi ve Travmatoloji', N'Kas, eklem ve iskelet sistemi hastalıkları');
END
GO

-- 2.2 Doktorlar (Poliklinik Id'lerini isimden bulup güvenli şekilde bağlıyoruz)
IF NOT EXISTS (SELECT 1 FROM dbo.Doctors)
BEGIN
    -- DECLARE: SQL içinde geçici değişken tanımlar.
    DECLARE @KardiyolojiId INT = (SELECT Id FROM dbo.Departments WHERE Name = N'Kardiyoloji');
    DECLARE @DahiliyeId    INT = (SELECT Id FROM dbo.Departments WHERE Name = N'Dahiliye');
    DECLARE @GozId         INT = (SELECT Id FROM dbo.Departments WHERE Name = N'Göz Hastalıkları');
    DECLARE @OrtopediId    INT = (SELECT Id FROM dbo.Departments WHERE Name = N'Ortopedi ve Travmatoloji');

    INSERT INTO dbo.Doctors (DepartmentId, FirstName, LastName, Title, LicenseNumber, Phone, Email)
    VALUES
        (@KardiyolojiId, N'Ayşe',   N'Yılmaz',  N'Prof. Dr.', N'DIP-1001', N'05320001001', N'ayse.yilmaz@caredesk.local'),
        (@KardiyolojiId, N'Mehmet', N'Kaya',    N'Uzm. Dr.',  N'DIP-1002', N'05320001002', N'mehmet.kaya@caredesk.local'),
        (@DahiliyeId,    N'Zeynep', N'Demir',   N'Uzm. Dr.',  N'DIP-1003', N'05320001003', N'zeynep.demir@caredesk.local'),
        (@GozId,         N'Can',    N'Arslan',  N'Op. Dr.',   N'DIP-1004', N'05320001004', N'can.arslan@caredesk.local'),
        (@OrtopediId,    N'Elif',   N'Şahin',   N'Uzm. Dr.',  N'DIP-1005', N'05320001005', N'elif.sahin@caredesk.local');
END
GO

-- 2.3 Örnek Hastalar (11 haneli geçerli TCKN formatıyla)
IF NOT EXISTS (SELECT 1 FROM dbo.Patients)
BEGIN
    INSERT INTO dbo.Patients (FirstName, LastName, IdentityNumber, DateOfBirth, Phone, Email, Address)
    VALUES
        (N'Ali',    N'Öztürk', '10000000001', '1990-05-14', N'05551112233', N'ali.ozturk@example.com',    N'Kadıköy, İstanbul'),
        (N'Selin',  N'Çelik',  '10000000002', '1985-11-22', N'05552223344', N'selin.celik@example.com',   N'Çankaya, Ankara'),
        (N'Burak',  N'Aydın',  '10000000003', '1998-03-08', N'05553334455', N'burak.aydin@example.com',   N'Karşıyaka, İzmir');
END
GO

-- 2.4 Örnek Randevular ve 1 Örnek Reçete
IF NOT EXISTS (SELECT 1 FROM dbo.Appointments)
BEGIN
    DECLARE @DocAyseId   INT = (SELECT Id FROM dbo.Doctors WHERE LicenseNumber = N'DIP-1001');
    DECLARE @DocZeynepId INT = (SELECT Id FROM dbo.Doctors WHERE LicenseNumber = N'DIP-1003');
    DECLARE @DocCanId    INT = (SELECT Id FROM dbo.Doctors WHERE LicenseNumber = N'DIP-1004');

    DECLARE @PatAliId    INT = (SELECT Id FROM dbo.Patients WHERE IdentityNumber = '10000000001');
    DECLARE @PatSelinId  INT = (SELECT Id FROM dbo.Patients WHERE IdentityNumber = '10000000002');
    DECLARE @PatBurakId  INT = (SELECT Id FROM dbo.Patients WHERE IdentityNumber = '10000000003');

    -- Bugünün tarihini saat kısmı olmadan alıyoruz; DATEADD ile dün/yarın gibi dinamik günler üretiyoruz.
    DECLARE @Today DATE = CAST(GETDATE() AS DATE);

    INSERT INTO dbo.Appointments (PatientId, DoctorId, AppointmentDate, AppointmentTime, Status, Complaint)
    VALUES
        -- 2 gün önce tamamlanmış bir Kardiyoloji randevusu (Status = 2: Completed)
        (@PatAliId,   @DocAyseId,   DATEADD(DAY, -2, @Today), '10:00:00', 2, N'Efor sırasında göğüs sıkışması'),
        -- Yarın için planlanmış bir Kardiyoloji randevusu (Status = 1: Scheduled)
        (@PatSelinId, @DocAyseId,   DATEADD(DAY,  1, @Today), '11:00:00', 1, N'Rutin tansiyon kontrolü'),
        -- 2 gün sonra için planlanmış Dahiliye randevusu (Status = 1: Scheduled)
        (@PatBurakId, @DocZeynepId, DATEADD(DAY,  2, @Today), '14:30:00', 1, N'Genel kan tahlili değerlendirmesi'),
        -- İptal edilmiş bir Göz randevusu (Status = 3: Cancelled)
        (@PatAliId,   @DocCanId,    DATEADD(DAY,  1, @Today), '15:00:00', 3, N'Göz kuruluğu şikayeti');

    -- Tamamlanmış olan ilk randevunun Id'sini alıp ona 1 örnek reçete bağlıyoruz (1:1 ilişki)
    DECLARE @CompletedAppId INT = (SELECT TOP 1 Id FROM dbo.Appointments WHERE Status = 2 ORDER BY Id);

    INSERT INTO dbo.Prescriptions (AppointmentId, Diagnosis, Medications, Notes)
    VALUES
        (
            @CompletedAppId,
            N'Hafif Hipertansiyon ve Efor Dispnesi',
            N'1) Coraspin 100mg (Günde 1, tok)  2) Beloc Zok 50mg (Sabah yarım tablet)',
            N'Tuz tüketimi azaltılacak, 15 gün sonra tansiyon takip çizelgesiyle kontrol önerilir.'
        );
END
GO