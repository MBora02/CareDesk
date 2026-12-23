using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.DataAccess.UnitOfWork;
using CareDesk.Entities.Concrete;
using Dapper;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.DataAccess.Repositories.Concrete
{
    public class PrescriptionRepository: IPrescriptionRepository
    {
        private readonly IUnitOfWork _unitOfWork;

        private const string BasePrescriptionSelect = @"
        SELECT
            pre.Id, pre.AppointmentId, pre.Diagnosis, pre.Medications, pre.Notes,
            pre.IssuedAt, pre.CreatedAt, pre.UpdatedAt, pre.IsActive,

            app.Id, app.PatientId, app.DoctorId, app.AppointmentDate, app.AppointmentTime,
            app.Status, app.Complaint, app.CreatedAt, app.UpdatedAt, app.IsActive,

            pat.Id, pat.UserId, pat.FirstName, pat.LastName, pat.IdentityNumber,
            pat.DateOfBirth, pat.Phone, pat.Email, pat.Address,
            pat.CreatedAt, pat.UpdatedAt, pat.IsActive,

            doc.Id, doc.DepartmentId, doc.UserId, doc.FirstName, doc.LastName,
            doc.Title, doc.LicenseNumber, doc.Phone, doc.Email,
            doc.CreatedAt, doc.UpdatedAt, doc.IsActive,

            dep.Id, dep.Name, dep.Description, dep.CreatedAt, dep.UpdatedAt, dep.IsActive
        FROM dbo.Prescriptions AS pre
        INNER JOIN dbo.Appointments AS app ON app.Id = pre.AppointmentId
        INNER JOIN dbo.Patients     AS pat ON pat.Id = app.PatientId
        INNER JOIN dbo.Doctors      AS doc ON doc.Id = app.DoctorId
        INNER JOIN dbo.Departments  AS dep ON dep.Id = doc.DepartmentId";

        public PrescriptionRepository(IUnitOfWork unitOfWork)
        {
            ArgumentNullException.ThrowIfNull(unitOfWork);
            _unitOfWork = unitOfWork;
        }

        private Task<IEnumerable<Prescription>> QueryWithDetailsAsync(string whereClause, object param)
        {
            var sql = $@"
            {BasePrescriptionSelect}
            WHERE pre.IsActive = 1 AND app.IsActive = 1 AND {whereClause}
            ORDER BY pre.IssuedAt DESC, pre.Id DESC;";

            return _unitOfWork.Connection.QueryAsync<Prescription, Appointment, Patient, Doctor, Department, Prescription>(
                sql,
                (prescription, appointment, patient, doctor, department) =>
                {
                    doctor.Department = department;
                    appointment.Doctor = doctor;
                    appointment.Patient = patient;
                    prescription.Appointment = appointment;
                    return prescription;
                },
                param: param,
                transaction: _unitOfWork.Transaction,
                splitOn: "Id,Id,Id,Id");
        }

        public async Task<Prescription?> GetByIdAsync(int id)
        {
            var results = await QueryWithDetailsAsync("pre.Id = @Id", new { Id = id });
            return results.FirstOrDefault();
        }

        public async Task<Prescription?> GetByAppointmentIdAsync(int appointmentId)
        {
            var results = await QueryWithDetailsAsync(
                "pre.AppointmentId = @AppointmentId",
                new { AppointmentId = appointmentId });

            return results.FirstOrDefault();
        }

        public async Task<IReadOnlyList<Prescription>> GetByPatientIdAsync(int patientId)
        {
            var results = await QueryWithDetailsAsync(
                "app.PatientId = @PatientId",
                new { PatientId = patientId });

            return results.ToList();
        }

        public async Task<IReadOnlyList<Prescription>> GetByDoctorIdAsync(int doctorId)
        {
            var results = await QueryWithDetailsAsync(
                "app.DoctorId = @DoctorId",
                new { DoctorId = doctorId });

            return results.ToList();
        }

        public async Task<bool> ExistsByAppointmentIdAsync(int appointmentId)
        {
            const string sql = @"
            SELECT COUNT(1)
            FROM dbo.Prescriptions
            WHERE AppointmentId = @AppointmentId AND IsActive = 1;";

            var count = await _unitOfWork.Connection.ExecuteScalarAsync<int>(
                sql,
                param: new { AppointmentId = appointmentId },
                transaction: _unitOfWork.Transaction);

            return count > 0;
        }

        public async Task<int> CreateAsync(Prescription prescription)
        {
            const string sql = @"
            INSERT INTO dbo.Prescriptions
                (AppointmentId, Diagnosis, Medications, Notes, IssuedAt, CreatedAt, IsActive)
            OUTPUT INSERTED.Id
            VALUES
                (@AppointmentId, @Diagnosis, @Medications, @Notes, @IssuedAt, @CreatedAt, @IsActive);";

            var newId = await _unitOfWork.Connection.ExecuteScalarAsync<int>(
                sql,
                param: new
                {
                    prescription.AppointmentId,
                    Diagnosis = prescription.Diagnosis.Trim(),
                    Medications = prescription.Medications.Trim(),
                    Notes = string.IsNullOrWhiteSpace(prescription.Notes) ? null : prescription.Notes.Trim(),
                    prescription.IssuedAt,
                    prescription.CreatedAt,
                    prescription.IsActive
                },
                transaction: _unitOfWork.Transaction);

            return newId;
        }
    }
}



