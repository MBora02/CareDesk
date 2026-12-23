-- ============================================================================
-- CareDesk Klinik Yönetim Sistemi - Veritabanı ve Tablo Şeması (Adım 6)
-- ============================================================================

-- DB_ID: 'CareDeskDb' adında bir veritabanı daha önce oluşturulmuş mu kontrol eder.
-- Yoksa (IS NULL) yeni veritabanını oluşturur.
IF DB_ID(N'CareDeskDb') IS NULL
BEGIN
    CREATE DATABASE CareDeskDb;
END
GO
-- GO: SQL Server'a "buraya kadar olan bloğu bitir, sonra sıradaki bloğa geç" komutudur.

-- Bundan sonraki tüm tabloların CareDeskDb içinde oluşturulmasını seçeriz.
USE CareDeskDb;
GO

-- Filtered Unique Index oluşturabilmek için MSSQL'de bu iki standart ayarın ON olması gerekir.
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- ============================================================================
-- 1. DEPARTMENTS (Poliklinikler) TABLOSU
-- ============================================================================
CREATE TABLE dbo.Departments
(
    -- IDENTITY(1,1): 1'den başlayıp her yeni satırda 1 artan birincil anahtar (Primary Key).
    Id          INT             IDENTITY(1,1) NOT NULL,
    -- NVARCHAR: Türkçe karakter destekli (Unicode) metin. NOT NULL: Boş bırakılamaz.
    Name        NVARCHAR(100)   NOT NULL,
    -- NULL: Açıklama isteğe bağlıdır, boş bırakılabilir.
    Description NVARCHAR(500)   NULL,
    -- SYSUTCDATETIME(): Kayıt eklenirken tarih verilmezse o anki UTC zamanını otomatik yazar.
    CreatedAt   DATETIME2       NOT NULL CONSTRAINT DF_Departments_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt   DATETIME2       NULL,
    -- BIT: C# bool karşılığıdır (1 = true / aktif, 0 = false / pasif).
    IsActive    BIT             NOT NULL CONSTRAINT DF_Departments_IsActive DEFAULT 1,

    -- Kısıtlar (Constraints): İsim vererek tanımlamak hata mesajlarını okumayı kolaylaştırır.
    CONSTRAINT PK_Departments PRIMARY KEY (Id),
    -- Aynı isimde iki poliklinik (örn. iki tane "Kardiyoloji") açılamaz.
    CONSTRAINT UQ_Departments_Name UNIQUE (Name)
);
GO

-- ============================================================================
-- 2. DOCTORS (Doktorlar) TABLOSU
-- ============================================================================
CREATE TABLE dbo.Doctors
(
    Id            INT            IDENTITY(1,1) NOT NULL,
    -- Doktorun bağlı olduğu polikliniğin Id'si (Foreign Key olacak).
    DepartmentId  INT            NOT NULL,
    -- ASP.NET Core Identity'deki AspNetUsers.Id sütunu NVARCHAR(450) tipindedir; birebir uyumlu tutuyoruz.
    UserId        NVARCHAR(450)  NULL,
    FirstName     NVARCHAR(60)   NOT NULL,
    LastName      NVARCHAR(60)   NOT NULL,
    -- N'Dr.': Metnin başındaki N harfi Unicode metin olduğunu belirtir.
    Title         NVARCHAR(30)   NOT NULL CONSTRAINT DF_Doctors_Title DEFAULT N'Dr.',
    -- Diploma / sicil numarası (Her doktor için benzersiz olacak).
    LicenseNumber NVARCHAR(50)   NOT NULL,
    Phone         NVARCHAR(20)   NULL,
    Email         NVARCHAR(150)  NULL,
    CreatedAt     DATETIME2      NOT NULL CONSTRAINT DF_Doctors_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt     DATETIME2      NULL,
    IsActive      BIT            NOT NULL CONSTRAINT DF_Doctors_IsActive DEFAULT 1,

    CONSTRAINT PK_Doctors PRIMARY KEY (Id),
    -- Foreign Key: DepartmentId değeri mutlaka dbo.Departments tablosunda var olan bir Id olmalıdır.
    CONSTRAINT FK_Doctors_Departments FOREIGN KEY (DepartmentId) REFERENCES dbo.Departments(Id),
    -- Aynı diploma/sicil numarasıyla ikinci bir doktor eklenemez.
    CONSTRAINT UQ_Doctors_LicenseNumber UNIQUE (LicenseNumber)
);
GO

-- Poliklinik seçildiğinde doktorları hızlıca getirmek için DepartmentId üzerine indeks ekliyoruz.
CREATE NONCLUSTERED INDEX IX_Doctors_DepartmentId
    ON dbo.Doctors (DepartmentId);
GO

-- ============================================================================
-- 3. PATIENTS (Hastalar) TABLOSU
-- ============================================================================
CREATE TABLE dbo.Patients
(
    Id             INT            IDENTITY(1,1) NOT NULL,
    -- Hastanın ASP.NET Core Identity kullanıcı hesabına opsiyonel bağlantısı.
    UserId         NVARCHAR(450)  NULL,
    FirstName      NVARCHAR(60)   NOT NULL,
    LastName       NVARCHAR(60)   NOT NULL,
    -- Sadece rakamlardan oluşacağı için VARCHAR(11) yeterlidir.
    IdentityNumber VARCHAR(11)    NOT NULL,
    -- Sadece tarih bilgisi (saat kısmı olmadan) tutar.
    DateOfBirth    DATE           NOT NULL,
    Phone          NVARCHAR(20)   NULL,
    Email          NVARCHAR(150)  NULL,
    Address        NVARCHAR(300)  NULL,
    CreatedAt      DATETIME2      NOT NULL CONSTRAINT DF_Patients_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt      DATETIME2      NULL,
    IsActive       BIT            NOT NULL CONSTRAINT DF_Patients_IsActive DEFAULT 1,

    CONSTRAINT PK_Patients PRIMARY KEY (Id),
    -- Aynı TC Kimlik Numarasıyla iki farklı hasta kaydı açılamaz.
    CONSTRAINT UQ_Patients_IdentityNumber UNIQUE (IdentityNumber),
    -- CHECK Kısıtı: TCKN tam 11 karakter olmalı VE içinde 0-9 dışında hiçbir karakter ([^0-9]) bulunmamalı.
    CONSTRAINT CK_Patients_IdentityNumber_Format CHECK (LEN(IdentityNumber) = 11 AND IdentityNumber NOT LIKE '%[^0-9]%'),
    -- CHECK Kısıtı: Doğum tarihi gelecekten bir gün olamaz.
    CONSTRAINT CK_Patients_DateOfBirth CHECK (DateOfBirth <= CAST(GETDATE() AS DATE))
);
GO

-- ============================================================================
-- 4. APPOINTMENTS (Randevular) TABLOSU
-- ============================================================================
CREATE TABLE dbo.Appointments
(
    Id              INT            IDENTITY(1,1) NOT NULL,
    PatientId       INT            NOT NULL,
    DoctorId        INT            NOT NULL,
    -- Randevunun günü (örn. '2026-12-25').
    AppointmentDate DATE           NOT NULL,
    -- Randevunun saati (örn. '09:30:00'). TIME(0) gereksiz mikrosaniye tutmaz.
    AppointmentTime TIME(0)        NOT NULL,
    -- C# AppointmentStatus enum karşılığı: 1=Scheduled, 2=Completed, 3=Cancelled, 4=NoShow.
    Status          INT            NOT NULL CONSTRAINT DF_Appointments_Status DEFAULT 1,
    Complaint       NVARCHAR(500)  NULL,
    CreatedAt       DATETIME2      NOT NULL CONSTRAINT DF_Appointments_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt       DATETIME2      NULL,
    IsActive        BIT            NOT NULL CONSTRAINT DF_Appointments_IsActive DEFAULT 1,

    CONSTRAINT PK_Appointments PRIMARY KEY (Id),
    CONSTRAINT FK_Appointments_Patients FOREIGN KEY (PatientId) REFERENCES dbo.Patients(Id),
    CONSTRAINT FK_Appointments_Doctors  FOREIGN KEY (DoctorId)  REFERENCES dbo.Doctors(Id),
    -- CHECK Kısıtı: Geçersiz bir durum kodu (örn. 0 veya 99) veritabanına asla yazılamaz.
    CONSTRAINT CK_Appointments_Status CHECK (Status IN (1, 2, 3, 4)),
    -- CHECK Kısıtı: Randevular yalnızca mesai saatleri (09:00 - 17:00) içinde alınabilir.
    CONSTRAINT CK_Appointments_WorkingHours CHECK (AppointmentTime >= '09:00:00' AND AppointmentTime <= '17:00:00')
);
GO

-- Hastanın kendi randevularını hızlıca listelemesi için PatientId üzerine indeks.
CREATE NONCLUSTERED INDEX IX_Appointments_PatientId
    ON dbo.Appointments (PatientId);
GO

-- KRİTİK MİMARİ KORUMA: FILTERED UNIQUE INDEX (Filtrelenmiş Tekil İndeks)
-- Aynı doktorun, aynı gün ve aynı saatine birden fazla aktif randevu alınmasını veritabanında engeller.
-- WHERE Status <> 3 AND IsActive = 1: İptal edilen (3) veya pasif yapılan randevular kilitten çıkar,
-- böylece iptal edilen bir saat dilimine başka bir hasta yeniden randevu alabilir!
CREATE UNIQUE NONCLUSTERED INDEX UX_Appointments_Doctor_Date_Time
    ON dbo.Appointments (DoctorId, AppointmentDate, AppointmentTime)
    WHERE Status <> 3 AND IsActive = 1;
GO

-- ============================================================================
-- 5. PRESCRIPTIONS (Reçeteler) TABLOSU
-- ============================================================================
CREATE TABLE dbo.Prescriptions
(
    Id            INT             IDENTITY(1,1) NOT NULL,
    -- Hangi randevuya yazıldığını tutan Foreign Key (1:1 ilişki).
    AppointmentId INT             NOT NULL,
    -- Doktorun koyduğu tanı / teşhis.
    Diagnosis     NVARCHAR(500)   NOT NULL,
    -- Reçete edilen ilaçlar ve kullanım talimatları.
    Medications   NVARCHAR(2000)  NOT NULL,
    -- Doktorun isteğe bağlı ek notları.
    Notes         NVARCHAR(1000)  NULL,
    -- Reçetenin kesildiği tarih-saat.
    IssuedAt      DATETIME2       NOT NULL CONSTRAINT DF_Prescriptions_IssuedAt DEFAULT SYSUTCDATETIME(),
    CreatedAt     DATETIME2       NOT NULL CONSTRAINT DF_Prescriptions_CreatedAt DEFAULT SYSUTCDATETIME(),
    UpdatedAt     DATETIME2       NULL,
    IsActive      BIT             NOT NULL CONSTRAINT DF_Prescriptions_IsActive DEFAULT 1,

    CONSTRAINT PK_Prescriptions PRIMARY KEY (Id),
    CONSTRAINT FK_Prescriptions_Appointments FOREIGN KEY (AppointmentId) REFERENCES dbo.Appointments(Id),
    -- 1:1 İLİŞKİ GARANTİSİ: Aynı randevuya ikinci bir reçete kesilmesini veritabanında engeller.
    CONSTRAINT UQ_Prescriptions_AppointmentId UNIQUE (AppointmentId)
);
GO


SELECT name AS TabloAdi FROM sys.tables ORDER BY name;

SELECT name AS IndeksAdi, is_unique, filter_definition
FROM sys.indexes
WHERE name = 'UX_Appointments_Doctor_Date_Time';