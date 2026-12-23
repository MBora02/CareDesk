using CareDesk.Business.Common;
using CareDesk.Entities.Concrete;
using CareDesk.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Business.Services.Abstract
{
    public interface IAppointmentService
    {
        Task<IReadOnlyList<Appointment>> GetAllAsync(
        int? doctorId = null,
        int? patientId = null,
        DateTime? date = null,
        AppointmentStatus? status = null);
        Task<Appointment?> GetByIdAsync(int id);
        Task<IReadOnlyList<TimeSpan>> GetAvailableSlotsAsync(int doctorId, DateTime date);
        Task<ServiceResult<int>> CreateAsync(Appointment appointment);
        Task<ServiceResult> CancelAsync(int appointmentId);
        Task<ServiceResult> CompleteAsync(int appointmentId);
    }
}
