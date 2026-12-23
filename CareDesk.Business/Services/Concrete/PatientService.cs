using CareDesk.Business.Common;
using CareDesk.Business.Services.Abstract;
using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.Entities.Concrete;
using CareDesk.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Business.Services.Concrete
{
    public class PatientService:IPatientService
    {
        private readonly IPatientRepository _patientRepository;
        private readonly IAppointmentRepository _appointmentRepository;

        public PatientService(
            IPatientRepository patientRepository,
            IAppointmentRepository appointmentRepository)
        {
            ArgumentNullException.ThrowIfNull(patientRepository);
            ArgumentNullException.ThrowIfNull(appointmentRepository);

            _patientRepository = patientRepository;
            _appointmentRepository = appointmentRepository;
        }

        public Task<IReadOnlyList<Patient>> GetAllAsync(string? searchTerm = null)
        {
            return _patientRepository.GetAllAsync(searchTerm);
        }

        public Task<Patient?> GetByIdAsync(int id)
        {
            if (id <= 0)
            {
                return Task.FromResult<Patient?>(null);
            }

            return _patientRepository.GetByIdAsync(id);
        }

        public Task<Patient?> GetByUserIdAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Task.FromResult<Patient?>(null);
            }

            return _patientRepository.GetByUserIdAsync(userId);
        }

        public async Task<ServiceResult<int>> CreateAsync(Patient patient)
        {
            var validationError = ValidatePatient(patient);
            if (validationError is not null)
            {
                return ServiceResult<int>.Fail(validationError);
            }

            if (await _patientRepository.ExistsByIdentityNumberAsync(patient.IdentityNumber))
            {
                return ServiceResult<int>.Fail("Bu TC Kimlik Numarası ile kayıtlı aktif bir hasta zaten mevcut.");
            }

            patient.CreatedAt = DateTime.UtcNow;
            patient.IsActive = true;

            var newId = await _patientRepository.CreateAsync(patient);
            return ServiceResult<int>.Ok(newId, "Hasta kaydı başarıyla oluşturuldu.");
        }

        public async Task<ServiceResult> UpdateAsync(Patient patient)
        {
            if (patient is null || patient.Id <= 0)
            {
                return ServiceResult.Fail("Geçersiz hasta bilgisi.");
            }

            var validationError = ValidatePatient(patient);
            if (validationError is not null)
            {
                return ServiceResult.Fail(validationError);
            }

            var existingPatient = await _patientRepository.GetByIdAsync(patient.Id);
            if (existingPatient is null)
            {
                return ServiceResult.Fail("Güncellenecek hasta kaydı bulunamadı.");
            }

            if (await _patientRepository.ExistsByIdentityNumberAsync(patient.IdentityNumber, excludeId: patient.Id))
            {
                return ServiceResult.Fail("Bu TC Kimlik Numarası başka bir hastaya ait.");
            }

            var updated = await _patientRepository.UpdateAsync(patient);
            if (!updated)
            {
                return ServiceResult.Fail("Hasta bilgileri güncellenemedi.");
            }

            return ServiceResult.Ok("Hasta bilgileri başarıyla güncellendi.");
        }

        public async Task<ServiceResult> DeleteAsync(int id)
        {
            if (id <= 0)
            {
                return ServiceResult.Fail("Geçersiz hasta numarası.");
            }

            var scheduledAppointments = await _appointmentRepository.GetAllAsync(
                patientId: id,
                status: AppointmentStatus.Scheduled);

            bool hasUpcomingAppointments = scheduledAppointments.Any(a => a.AppointmentDateTime >= DateTime.Now);
            if (hasUpcomingAppointments)
            {
                return ServiceResult.Fail(
                    "Bu hastanın yaklaşan planlanmış randevuları bulunduğu için silinemez. Önce randevuları iptal edin.");
            }

            var deleted = await _patientRepository.SoftDeleteAsync(id);
            if (!deleted)
            {
                return ServiceResult.Fail("Silinecek hasta kaydı bulunamadı.");
            }

            return ServiceResult.Ok("Hasta kaydı başarıyla pasife alındı.");
        }

        private static string? ValidatePatient(Patient? patient)
        {
            if (patient is null)
            {
                return "Hasta bilgileri boş olamaz.";
            }

            if (string.IsNullOrWhiteSpace(patient.FirstName) || patient.FirstName.Trim().Length < 2)
            {
                return "Hasta adı en az 2 karakter olmalıdır.";
            }

            if (string.IsNullOrWhiteSpace(patient.LastName) || patient.LastName.Trim().Length < 2)
            {
                return "Hasta soyadı en az 2 karakter olmalıdır.";
            }

            if (string.IsNullOrWhiteSpace(patient.IdentityNumber))
            {
                return "TC Kimlik Numarası boş bırakılamaz.";
            }

            var trimmedIdentity = patient.IdentityNumber.Trim();
            if (trimmedIdentity.Length != 11 || !trimmedIdentity.All(char.IsAsciiDigit))
            {
                return "TC Kimlik Numarası tam 11 haneli ve yalnızca rakamlardan oluşmalıdır.";
            }

            var dob = patient.DateOfBirth.Date;
            if (dob > DateTime.Today || dob < new DateTime(1900, 1, 1))
            {
                return "Lütfen geçerli bir doğum tarihi girin.";
            }

            if (!string.IsNullOrWhiteSpace(patient.Email) && !patient.Email.Contains('@'))
            {
                return "Lütfen geçerli bir e-posta adresi girin.";
            }

            return null;
        }
    }
}
