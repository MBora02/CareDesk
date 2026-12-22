using CareDesk.Entities.Concrete;
using CareDesk.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.DataAccess.Repositories.Abstract
{
    public interface IAppointmentRepository
    {
        Task<IReadOnlyList<Appointment>> GetAllAsync(
        int? doctorId = null,
        int? patientId = null,
        DateTime? date = null,
        AppointmentStatus? status = null);

        Task<Appointment?> GetByIdAsync(int id);

        Task<IReadOnlyList<TimeSpan>> GetBookedTimesAsync(int doctorId, DateTime appointmentDate);

        Task<bool> HasConflictAsync(
            int doctorId,
            DateTime appointmentDate,
            TimeSpan appointmentTime,
            int? excludeAppointmentId = null);

        Task<int> CreateAsync(Appointment appointment);

        Task<bool> UpdateStatusAsync(int id, AppointmentStatus newStatus);
    }
}
