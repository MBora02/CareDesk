using CareDesk.Entities.Concrete;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.DataAccess.Repositories.Abstract
{
    public interface IPrescriptionRepository
    {
        Task<Prescription?> GetByIdAsync(int id);
        Task<Prescription?> GetByAppointmentIdAsync(int appointmentId);
        Task<IReadOnlyList<Prescription>> GetByPatientIdAsync(int patientId);
        Task<IReadOnlyList<Prescription>> GetByDoctorIdAsync(int doctorId);
        Task<bool> ExistsByAppointmentIdAsync(int appointmentId);
        Task<int> CreateAsync(Prescription prescription);
    }
}
