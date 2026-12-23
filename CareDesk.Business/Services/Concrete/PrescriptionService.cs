using CareDesk.Business.Common;
using CareDesk.Business.Services.Abstract;
using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.DataAccess.UnitOfWork;
using CareDesk.Entities.Concrete;
using CareDesk.Entities.Enums;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Business.Services.Concrete
{
    public class PrescriptionService:IPrescriptionService
    {
        private readonly IPrescriptionRepository _prescriptionRepository;
        private readonly IAppointmentRepository _appointmentRepository;
        private readonly IUnitOfWork _unitOfWork;

        public PrescriptionService(
            IPrescriptionRepository prescriptionRepository,
            IAppointmentRepository appointmentRepository,
            IUnitOfWork unitOfWork)
        {
            ArgumentNullException.ThrowIfNull(prescriptionRepository);
            ArgumentNullException.ThrowIfNull(appointmentRepository);
            ArgumentNullException.ThrowIfNull(unitOfWork);

            _prescriptionRepository = prescriptionRepository;
            _appointmentRepository = appointmentRepository;
            _unitOfWork = unitOfWork;
        }

        public Task<Prescription?> GetByIdAsync(int id)
        {
            if (id <= 0)
            {
                return Task.FromResult<Prescription?>(null);
            }

            return _prescriptionRepository.GetByIdAsync(id);
        }

        public Task<Prescription?> GetByAppointmentIdAsync(int appointmentId)
        {
            if (appointmentId <= 0)
            {
                return Task.FromResult<Prescription?>(null);
            }

            return _prescriptionRepository.GetByAppointmentIdAsync(appointmentId);
        }

        public Task<IReadOnlyList<Prescription>> GetByPatientIdAsync(int patientId)
        {
            if (patientId <= 0)
            {
                return Task.FromResult<IReadOnlyList<Prescription>>(Array.Empty<Prescription>());
            }

            return _prescriptionRepository.GetByPatientIdAsync(patientId);
        }

        public Task<IReadOnlyList<Prescription>> GetByDoctorIdAsync(int doctorId)
        {
            if (doctorId <= 0)
            {
                return Task.FromResult<IReadOnlyList<Prescription>>(Array.Empty<Prescription>());
            }

            return _prescriptionRepository.GetByDoctorIdAsync(doctorId);
        }

        public async Task<ServiceResult<int>> CreateAsync(Prescription prescription, int? actingDoctorId = null)
        {
            var validationError = ValidatePrescription(prescription);
            if (validationError is not null)
            {
                return ServiceResult<int>.Fail(validationError);
            }

            var appointment = await _appointmentRepository.GetByIdAsync(prescription.AppointmentId);
            if (appointment is null)
            {
                return ServiceResult<int>.Fail("Reçete yazılacak randevu bulunamadı.");
            }

            if (actingDoctorId.HasValue && appointment.DoctorId != actingDoctorId.Value)
            {
                return ServiceResult<int>.Fail("Yalnızca kendi randevunuz için reçete yazabilirsiniz.");
            }

            if (appointment.Status != AppointmentStatus.Completed)
            {
                return ServiceResult<int>.Fail("Yalnızca tamamlanmış randevular için reçete yazılabilir.");
            }

            if (await _prescriptionRepository.ExistsByAppointmentIdAsync(prescription.AppointmentId))
            {
                return ServiceResult<int>.Fail("Bu randevu için zaten bir reçete oluşturulmuş.");
            }

            prescription.IssuedAt = DateTime.UtcNow;
            prescription.CreatedAt = DateTime.UtcNow;
            prescription.IsActive = true;

            try
            {
                var newId = await _prescriptionRepository.CreateAsync(prescription);
                return ServiceResult<int>.Ok(newId, "Reçete başarıyla oluşturuldu.");
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                return ServiceResult<int>.Fail("Bu randevu için zaten bir reçete oluşturulmuş.");
            }
        }

        public async Task<ServiceResult<int>> CompleteAppointmentAndCreatePrescriptionAsync(
            Prescription prescription,
            int? actingDoctorId = null)
        {
            var validationError = ValidatePrescription(prescription);
            if (validationError is not null)
            {
                return ServiceResult<int>.Fail(validationError);
            }

            var appointment = await _appointmentRepository.GetByIdAsync(prescription.AppointmentId);
            if (appointment is null)
            {
                return ServiceResult<int>.Fail("Randevu bulunamadı.");
            }

            if (actingDoctorId.HasValue && appointment.DoctorId != actingDoctorId.Value)
            {
                return ServiceResult<int>.Fail("Yalnızca kendi randevunuzu tamamlayıp reçete yazabilirsiniz.");
            }

            if (appointment.Status is not (AppointmentStatus.Scheduled or AppointmentStatus.Completed))
            {
                return ServiceResult<int>.Fail("İptal edilmiş veya gerçekleşmemiş randevuya reçete yazılamaz.");
            }

            if (await _prescriptionRepository.ExistsByAppointmentIdAsync(prescription.AppointmentId))
            {
                return ServiceResult<int>.Fail("Bu randevu için zaten bir reçete oluşturulmuş.");
            }

            prescription.IssuedAt = DateTime.UtcNow;
            prescription.CreatedAt = DateTime.UtcNow;
            prescription.IsActive = true;

            _unitOfWork.BeginTransaction();
            try
            {
                if (appointment.Status == AppointmentStatus.Scheduled)
                {
                    await _appointmentRepository.UpdateStatusAsync(appointment.Id, AppointmentStatus.Completed);
                }
                var newPrescriptionId = await _prescriptionRepository.CreateAsync(prescription);

                _unitOfWork.Commit();

                return ServiceResult<int>.Ok(newPrescriptionId, "Muayene tamamlandı ve reçete başarıyla oluşturuldu.");
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                _unitOfWork.Rollback();
                return ServiceResult<int>.Fail("Bu randevu için zaten bir reçete oluşturulmuş.");
            }
            catch
            {
                _unitOfWork.Rollback();
                throw;
            }
        }

        private static string? ValidatePrescription(Prescription? prescription)
        {
            if (prescription is null)
            {
                return "Reçete bilgileri boş olamaz.";
            }

            if (prescription.AppointmentId <= 0)
            {
                return "Geçersiz randevu numarası.";
            }

            if (string.IsNullOrWhiteSpace(prescription.Diagnosis) || prescription.Diagnosis.Trim().Length < 3)
            {
                return "Tanı / teşhis alanı en az 3 karakter olmalıdır.";
            }

            if (prescription.Diagnosis.Trim().Length > 500)
            {
                return "Tanı / teşhis alanı en fazla 500 karakter olabilir.";
            }

            if (string.IsNullOrWhiteSpace(prescription.Medications) || prescription.Medications.Trim().Length < 3)
            {
                return "Yazılan ilaçlar ve kullanım bilgisi en az 3 karakter olmalıdır.";
            }

            if (prescription.Medications.Trim().Length > 2000)
            {
                return "İlaç bilgileri en fazla 2000 karakter olabilir.";
            }

            if (prescription.Notes is not null && prescription.Notes.Trim().Length > 1000)
            {
                return "Doktor notları en fazla 1000 karakter olabilir.";
            }

            return null;
        }
    }
}
