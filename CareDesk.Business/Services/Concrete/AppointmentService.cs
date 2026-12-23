using CareDesk.Business.Common;
using CareDesk.Business.Services.Abstract;
using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.Entities.Concrete;
using CareDesk.Entities.Enums;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Business.Services.Concrete
{
    public class AppointmentService:IAppointmentService
    {
        public static readonly IReadOnlyList<TimeSpan> AllWorkingSlots = new[]
    {
        new TimeSpan(9, 0, 0),  new TimeSpan(9, 30, 0),
        new TimeSpan(10, 0, 0), new TimeSpan(10, 30, 0),
        new TimeSpan(11, 0, 0), new TimeSpan(11, 30, 0),

        new TimeSpan(13, 0, 0), new TimeSpan(13, 30, 0),
        new TimeSpan(14, 0, 0), new TimeSpan(14, 30, 0),
        new TimeSpan(15, 0, 0), new TimeSpan(15, 30, 0),
        new TimeSpan(16, 0, 0), new TimeSpan(16, 30, 0)
    };

        private readonly IAppointmentRepository _appointmentRepository;
        private readonly IDoctorRepository _doctorRepository;
        private readonly IPatientRepository _patientRepository;

        public AppointmentService(
            IAppointmentRepository appointmentRepository,
            IDoctorRepository doctorRepository,
            IPatientRepository patientRepository)
        {
            ArgumentNullException.ThrowIfNull(appointmentRepository);
            ArgumentNullException.ThrowIfNull(doctorRepository);
            ArgumentNullException.ThrowIfNull(patientRepository);

            _appointmentRepository = appointmentRepository;
            _doctorRepository = doctorRepository;
            _patientRepository = patientRepository;
        }

        public Task<IReadOnlyList<Appointment>> GetAllAsync(
            int? doctorId = null,
            int? patientId = null,
            DateTime? date = null,
            AppointmentStatus? status = null)
        {
            return _appointmentRepository.GetAllAsync(doctorId, patientId, date, status);
        }

        public Task<Appointment?> GetByIdAsync(int id)
        {
            if (id <= 0)
            {
                return Task.FromResult<Appointment?>(null);
            }

            return _appointmentRepository.GetByIdAsync(id);
        }

        public async Task<IReadOnlyList<TimeSpan>> GetAvailableSlotsAsync(int doctorId, DateTime date)
        {
            var targetDate = date.Date;

            if (doctorId <= 0 || targetDate < DateTime.Today || IsWeekend(targetDate))
            {
                return Array.Empty<TimeSpan>();
            }

            var bookedTimes = await _appointmentRepository.GetBookedTimesAsync(doctorId, targetDate);

            var bookedSet = new HashSet<TimeSpan>(bookedTimes);
            var now = DateTime.Now;

            var availableSlots = AllWorkingSlots
                .Where(slot => !bookedSet.Contains(slot) && (targetDate + slot) > now)
                .ToList();

            return availableSlots;
        }

        public async Task<ServiceResult<int>> CreateAsync(Appointment appointment)
        {
            if (appointment is null)
            {
                return ServiceResult<int>.Fail("Randevu bilgileri boş olamaz.");
            }

            if (appointment.DoctorId <= 0)
            {
                return ServiceResult<int>.Fail("Lütfen geçerli bir doktor seçin.");
            }

            if (appointment.PatientId <= 0)
            {
                return ServiceResult<int>.Fail("Lütfen geçerli bir hasta seçin.");
            }

            if (IsWeekend(appointment.AppointmentDate))
            {
                return ServiceResult<int>.Fail("Hafta sonu (Cumartesi ve Pazar) günleri için randevu alınamaz.");
            }

            if (!AllWorkingSlots.Contains(appointment.AppointmentTime))
            {
                return ServiceResult<int>.Fail(
                    "Randevu yalnızca mesai saat dilimlerinden (09:00-11:30 ve 13:00-16:30 arası 30 dakikalık dilimler) seçilebilir.");
            }

            if (appointment.AppointmentDateTime <= DateTime.Now)
            {
                return ServiceResult<int>.Fail("Geçmiş bir tarih veya saat için randevu oluşturulamaz.");
            }

            var doctor = await _doctorRepository.GetByIdAsync(appointment.DoctorId);
            if (doctor is null)
            {
                return ServiceResult<int>.Fail("Seçilen doktor bulunamadı veya aktif değil.");
            }

            var patient = await _patientRepository.GetByIdAsync(appointment.PatientId);
            if (patient is null)
            {
                return ServiceResult<int>.Fail("Seçilen hasta bulunamadı veya aktif değil.");
            }

            bool hasConflict = await _appointmentRepository.HasConflictAsync(
                appointment.DoctorId,
                appointment.AppointmentDate,
                appointment.AppointmentTime);

            if (hasConflict)
            {
                return ServiceResult<int>.Fail(
                    "Seçilen doktorun bu gün ve saatte başka bir aktif randevusu bulunmaktadır.");
            }

            appointment.AppointmentDate = appointment.AppointmentDate.Date;
            appointment.Status = AppointmentStatus.Scheduled;
            appointment.CreatedAt = DateTime.UtcNow;
            appointment.IsActive = true;

            try
            {
                var newId = await _appointmentRepository.CreateAsync(appointment);
                return ServiceResult<int>.Ok(newId, "Randevunuz başarıyla oluşturuldu.");
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                return ServiceResult<int>.Fail(
                    "Bu saat dilimi az önce başka bir hasta tarafından alındı. Lütfen farklı bir saat seçin.");
            }
        }

        public async Task<ServiceResult> CancelAsync(int appointmentId)
        {
            if (appointmentId <= 0)
            {
                return ServiceResult.Fail("Geçersiz randevu numarası.");
            }

            var appointment = await _appointmentRepository.GetByIdAsync(appointmentId);
            if (appointment is null)
            {
                return ServiceResult.Fail("İptal edilecek randevu bulunamadı.");
            }

            if (appointment.Status == AppointmentStatus.Completed)
            {
                return ServiceResult.Fail("Tamamlanmış bir randevu iptal edilemez.");
            }

            if (appointment.Status == AppointmentStatus.Cancelled)
            {
                return ServiceResult.Fail("Bu randevu zaten iptal edilmiş.");
            }

            var updated = await _appointmentRepository.UpdateStatusAsync(appointmentId, AppointmentStatus.Cancelled);
            if (!updated)
            {
                return ServiceResult.Fail("Randevu iptal edilemedi.");
            }

            return ServiceResult.Ok("Randevu başarıyla iptal edildi.");
        }

        public async Task<ServiceResult> CompleteAsync(int appointmentId)
        {
            if (appointmentId <= 0)
            {
                return ServiceResult.Fail("Geçersiz randevu numarası.");
            }

            var appointment = await _appointmentRepository.GetByIdAsync(appointmentId);
            if (appointment is null)
            {
                return ServiceResult.Fail("Randevu bulunamadı.");
            }
            if (appointment.Status != AppointmentStatus.Scheduled)
            {
                return ServiceResult.Fail("Yalnızca planlanmış (bekleyen) durumdaki randevular tamamlanabilir.");
            }

            var updated = await _appointmentRepository.UpdateStatusAsync(appointmentId, AppointmentStatus.Completed);
            if (!updated)
            {
                return ServiceResult.Fail("Randevu durumu güncellenemedi.");
            }

            return ServiceResult.Ok("Randevu tamamlandı olarak işaretlendi.");
        }
        private static bool IsWeekend(DateTime date)
        {
            return date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        }
    }
}
