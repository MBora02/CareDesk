using CareDesk.Business.Common;
using CareDesk.Entities.Concrete;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Business.Services.Abstract
{
    public interface IPrescriptionService
    {
        Task<Prescription?> GetByIdAsync(int id);
        Task<Prescription?> GetByAppointmentIdAsync(int appointmentId);
        Task<IReadOnlyList<Prescription>> GetByPatientIdAsync(int patientId);
        Task<IReadOnlyList<Prescription>> GetByDoctorIdAsync(int doctorId);
        Task<ServiceResult<int>> CreateAsync(Prescription prescription, int? actingDoctorId = null);
        Task<ServiceResult<int>> CompleteAppointmentAndCreatePrescriptionAsync(
            Prescription prescription,
            int? actingDoctorId = null);
    }
}

