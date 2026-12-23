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
    public class DoctorService:IDoctorService
    {
        private readonly IDoctorRepository _doctorRepository;
        private readonly IDepartmentRepository _departmentRepository;
        private readonly IAppointmentRepository _appointmentRepository;

        public DoctorService(
            IDoctorRepository doctorRepository,
            IDepartmentRepository departmentRepository,
            IAppointmentRepository appointmentRepository)
        {
            ArgumentNullException.ThrowIfNull(doctorRepository);
            ArgumentNullException.ThrowIfNull(departmentRepository);
            ArgumentNullException.ThrowIfNull(appointmentRepository);

            _doctorRepository = doctorRepository;
            _departmentRepository = departmentRepository;
            _appointmentRepository = appointmentRepository;
        }

        public Task<IReadOnlyList<Doctor>> GetAllAsync(int? departmentId = null, string? searchTerm = null)
        {
            return _doctorRepository.GetAllAsync(departmentId, searchTerm);
        }

        public Task<IReadOnlyList<Doctor>> GetByDepartmentIdAsync(int departmentId)
        {
            if (departmentId <= 0)
            {
                return Task.FromResult<IReadOnlyList<Doctor>>(Array.Empty<Doctor>());
            }

            return _doctorRepository.GetByDepartmentIdAsync(departmentId);
        }

        public Task<Doctor?> GetByIdAsync(int id)
        {
            if (id <= 0)
            {
                return Task.FromResult<Doctor?>(null);
            }

            return _doctorRepository.GetByIdAsync(id);
        }

        public Task<Doctor?> GetByUserIdAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Task.FromResult<Doctor?>(null);
            }

            return _doctorRepository.GetByUserIdAsync(userId);
        }

        public async Task<ServiceResult<int>> CreateAsync(Doctor doctor)
        {
            var validationError = ValidateDoctor(doctor);
            if (validationError is not null)
            {
                return ServiceResult<int>.Fail(validationError);
            }

            var department = await _departmentRepository.GetByIdAsync(doctor.DepartmentId);
            if (department is null)
            {
                return ServiceResult<int>.Fail("Seçilen poliklinik bulunamadı veya aktif değil.");
            }

            if (await _doctorRepository.ExistsByLicenseNumberAsync(doctor.LicenseNumber))
            {
                return ServiceResult<int>.Fail("Bu diploma/sicil numarasına sahip aktif bir doktor zaten kayıtlı.");
            }

            doctor.CreatedAt = DateTime.UtcNow;
            doctor.IsActive = true;

            var newId = await _doctorRepository.CreateAsync(doctor);
            return ServiceResult<int>.Ok(newId, "Doktor başarıyla eklendi.");
        }

        public async Task<ServiceResult> UpdateAsync(Doctor doctor)
        {
            if (doctor is null || doctor.Id <= 0)
            {
                return ServiceResult.Fail("Geçersiz doktor bilgisi.");
            }

            var validationError = ValidateDoctor(doctor);
            if (validationError is not null)
            {
                return ServiceResult.Fail(validationError);
            }

            var existingDoctor = await _doctorRepository.GetByIdAsync(doctor.Id);
            if (existingDoctor is null)
            {
                return ServiceResult.Fail("Güncellenecek doktor bulunamadı.");
            }

            var department = await _departmentRepository.GetByIdAsync(doctor.DepartmentId);
            if (department is null)
            {
                return ServiceResult.Fail("Seçilen poliklinik bulunamadı veya aktif değil.");
            }

            if (await _doctorRepository.ExistsByLicenseNumberAsync(doctor.LicenseNumber, excludeId: doctor.Id))
            {
                return ServiceResult.Fail("Bu diploma/sicil numarası başka bir doktora ait.");
            }

            var updated = await _doctorRepository.UpdateAsync(doctor);
            if (!updated)
            {
                return ServiceResult.Fail("Doktor bilgileri güncellenemedi.");
            }

            return ServiceResult.Ok("Doktor bilgileri başarıyla güncellendi.");
        }

        public async Task<ServiceResult> DeleteAsync(int id)
        {
            if (id <= 0)
            {
                return ServiceResult.Fail("Geçersiz doktor numarası.");
            }

            var scheduledAppointments = await _appointmentRepository.GetAllAsync(
                doctorId: id,
                status: AppointmentStatus.Scheduled);

            bool hasUpcomingAppointments = scheduledAppointments.Any(a => a.AppointmentDateTime >= DateTime.Now);
            if (hasUpcomingAppointments)
            {
                return ServiceResult.Fail(
                    "Bu doktorun yaklaşan planlanmış randevuları bulunduğu için silinemez. Önce randevuları iptal edin.");
            }

            var deleted = await _doctorRepository.SoftDeleteAsync(id);
            if (!deleted)
            {
                return ServiceResult.Fail("Silinecek doktor bulunamadı.");
            }

            return ServiceResult.Ok("Doktor kaydı başarıyla pasife alındı.");
        }

        private static string? ValidateDoctor(Doctor? doctor)
        {
            if (doctor is null)
            {
                return "Doktor bilgileri boş olamaz.";
            }

            if (doctor.DepartmentId <= 0)
            {
                return "Lütfen geçerli bir poliklinik seçin.";
            }

            if (string.IsNullOrWhiteSpace(doctor.FirstName) || doctor.FirstName.Trim().Length < 2)
            {
                return "Doktor adı en az 2 karakter olmalıdır.";
            }

            if (string.IsNullOrWhiteSpace(doctor.LastName) || doctor.LastName.Trim().Length < 2)
            {
                return "Doktor soyadı en az 2 karakter olmalıdır.";
            }

            if (string.IsNullOrWhiteSpace(doctor.Title) || doctor.Title.Trim().Length > 30)
            {
                return "Doktor ünvanı boş bırakılamaz ve en fazla 30 karakter olabilir.";
            }

            if (string.IsNullOrWhiteSpace(doctor.LicenseNumber) || doctor.LicenseNumber.Trim().Length < 3)
            {
                return "Geçerli bir diploma/sicil numarası girilmelidir.";
            }

            if (!string.IsNullOrWhiteSpace(doctor.Email) && !doctor.Email.Contains('@'))
            {
                return "Lütfen geçerli bir e-posta adresi girin.";
            }

            return null;
        }
    }
}
