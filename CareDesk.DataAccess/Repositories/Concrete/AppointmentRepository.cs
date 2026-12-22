using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.DataAccess.UnitOfWork;
using CareDesk.Entities.Concrete;
using CareDesk.Entities.Enums;
using Dapper;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.DataAccess.Repositories.Concrete
{
    public class AppointmentRepository:IAppointmentRepository
    {
        private readonly IUnitOfWork _unitOfWork;
        private const string BaseAppointmentSelect = @"
        SELECT
            app.Id, app.PatientId, app.DoctorId, app.AppointmentDate, app.AppointmentTime,
            app.Status, app.Complaint, app.CreatedAt, app.UpdatedAt, app.IsActive,

            pat.Id, pat.UserId, pat.FirstName, pat.LastName, pat.IdentityNumber,
            pat.DateOfBirth, pat.Phone, pat.Email, pat.Address,
            pat.CreatedAt, pat.UpdatedAt, pat.IsActive,

            doc.Id, doc.DepartmentId, doc.UserId, doc.FirstName, doc.LastName,
            doc.Title, doc.LicenseNumber, doc.Phone, doc.Email,
            doc.CreatedAt, doc.UpdatedAt, doc.IsActive,

            dep.Id, dep.Name, dep.Description, dep.CreatedAt, dep.UpdatedAt, dep.IsActive
        FROM dbo.Appointments AS app
        INNER JOIN dbo.Patients    AS pat ON pat.Id = app.PatientId
        INNER JOIN dbo.Doctors     AS doc ON doc.Id = app.DoctorId
        INNER JOIN dbo.Departments AS dep ON dep.Id = doc.DepartmentId";

        public AppointmentRepository(IUnitOfWork unitOfWork)
        {
            ArgumentNullException.ThrowIfNull(unitOfWork);
            _unitOfWork = unitOfWork;
        }

        public async Task<IReadOnlyList<Appointment>> GetAllAsync(
        int? doctorId = null,
        int? patientId = null,
        DateTime? date = null,
        AppointmentStatus? status = null)
        {
            var sql = $@"
            {BaseAppointmentSelect}
            WHERE app.IsActive = 1
              AND (@DoctorId  IS NULL OR app.DoctorId = @DoctorId)
              AND (@PatientId IS NULL OR app.PatientId = @PatientId)
              AND (@Date      IS NULL OR app.AppointmentDate = @Date)
              AND (@Status    IS NULL OR app.Status = @Status)
            ORDER BY app.AppointmentDate DESC, app.AppointmentTime ASC;";

            var appointments = await _unitOfWork.Connection.QueryAsync<Appointment, Patient, Doctor, Department, Appointment>(
                sql,
                (appointment, patient, doctor, department) =>
                {
                    doctor.Department = department;
                    appointment.Doctor = doctor;
                    appointment.Patient = patient;
                    return appointment;
                },
                param: new
                {
                    DoctorId = doctorId,
                    PatientId = patientId,
                    Date = date?.Date,
                    Status = (int?)status
                },
                transaction: _unitOfWork.Transaction,
                splitOn: "Id,Id,Id");

            return appointments.ToList();
        }

        public async Task<Appointment?> GetByIdAsync(int id)
        {
            var sql = $@"
            {BaseAppointmentSelect}
            WHERE app.Id = @Id AND app.IsActive = 1;";

            var appointments = await _unitOfWork.Connection.QueryAsync<Appointment, Patient, Doctor, Department, Appointment>(
                sql,
                (appointment, patient, doctor, department) =>
                {
                    doctor.Department = department;
                    appointment.Doctor = doctor;
                    appointment.Patient = patient;
                    return appointment;
                },
                param: new { Id = id },
                transaction: _unitOfWork.Transaction,
                splitOn: "Id,Id,Id");

            return appointments.FirstOrDefault();
        }

        public async Task<IReadOnlyList<TimeSpan>> GetBookedTimesAsync(int doctorId, DateTime appointmentDate)
        {
            const string sql = @"
            SELECT AppointmentTime
            FROM dbo.Appointments
            WHERE DoctorId = @DoctorId
              AND AppointmentDate = @AppointmentDate
              AND IsActive = 1
              AND Status <> @CancelledStatus
            ORDER BY AppointmentTime ASC;";

            var bookedTimes = await _unitOfWork.Connection.QueryAsync<TimeSpan>(
                sql,
                param: new
                {
                    DoctorId = doctorId,
                    AppointmentDate = appointmentDate.Date,
                    CancelledStatus = (int)AppointmentStatus.Cancelled
                },
                transaction: _unitOfWork.Transaction);

            return bookedTimes.ToList();
        }

        public async Task<bool> HasConflictAsync(
            int doctorId,
            DateTime appointmentDate,
            TimeSpan appointmentTime,
            int? excludeAppointmentId = null)
        {
            const string sql = @"
            SELECT COUNT(1)
            FROM dbo.Appointments
            WHERE DoctorId = @DoctorId
              AND AppointmentDate = @AppointmentDate
              AND AppointmentTime = @AppointmentTime
              AND IsActive = 1
              AND Status <> @CancelledStatus
              AND (@ExcludeId IS NULL OR Id <> @ExcludeId);";

            var count = await _unitOfWork.Connection.ExecuteScalarAsync<int>(
                sql,
                param: new
                {
                    DoctorId = doctorId,
                    AppointmentDate = appointmentDate.Date,
                    AppointmentTime = appointmentTime,
                    CancelledStatus = (int)AppointmentStatus.Cancelled,
                    ExcludeId = excludeAppointmentId
                },
                transaction: _unitOfWork.Transaction);

            return count > 0;
        }

        public async Task<int> CreateAsync(Appointment appointment)
        {
            const string sql = @"
            INSERT INTO dbo.Appointments
                (PatientId, DoctorId, AppointmentDate, AppointmentTime, Status, Complaint, CreatedAt, IsActive)
            OUTPUT INSERTED.Id
            VALUES
                (@PatientId, @DoctorId, @AppointmentDate, @AppointmentTime, @Status, @Complaint, @CreatedAt, @IsActive);";

            var newId = await _unitOfWork.Connection.ExecuteScalarAsync<int>(
                sql,
                param: new
                {
                    appointment.PatientId,
                    appointment.DoctorId,
                    AppointmentDate = appointment.AppointmentDate.Date,
                    appointment.AppointmentTime,
                    Status = (int)appointment.Status,
                    Complaint = string.IsNullOrWhiteSpace(appointment.Complaint) ? null : appointment.Complaint.Trim(),
                    appointment.CreatedAt,
                    appointment.IsActive
                },
                transaction: _unitOfWork.Transaction);

            return newId;
        }

        public async Task<bool> UpdateStatusAsync(int id, AppointmentStatus newStatus)
        {
            const string sql = @"
            UPDATE dbo.Appointments
            SET Status = @Status,
                UpdatedAt = @UpdatedAt
            WHERE Id = @Id AND IsActive = 1;";

            var affectedRows = await _unitOfWork.Connection.ExecuteAsync(
                sql,
                param: new
                {
                    Id = id,
                    Status = (int)newStatus,
                    UpdatedAt = DateTime.UtcNow
                },
                transaction: _unitOfWork.Transaction);

            return affectedRows > 0;
        }
    }
}
