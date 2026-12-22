using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.DataAccess.UnitOfWork;
using CareDesk.Entities.Concrete;
using Dapper;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.DataAccess.Repositories.Concrete
{
    public class DoctorRepository:IDoctorRepository
    {
        private readonly IUnitOfWork _unitOfWork;
        private const string BaseDoctorWithDepartmentSelect = @"
            SELECT
            doc.Id, doc.DepartmentId, doc.UserId, doc.FirstName, doc.LastName,
            doc.Title, doc.LicenseNumber, doc.Phone, doc.Email,
            doc.CreatedAt, doc.UpdatedAt, doc.IsActive,
            dep.Id, dep.Name, dep.Description, dep.CreatedAt, dep.UpdatedAt, dep.IsActive
        FROM dbo.Doctors AS doc
        INNER JOIN dbo.Departments AS dep ON dep.Id = doc.DepartmentId";

        public DoctorRepository(IUnitOfWork unitOfWork)
        {
            ArgumentNullException.ThrowIfNull(unitOfWork);
            _unitOfWork = unitOfWork;
        }

        public async Task<IReadOnlyList<Doctor>> GetAllAsync(int? departmentId = null, string? searchTerm = null)
        {
            var sql = $@"
            {BaseDoctorWithDepartmentSelect}
            WHERE doc.IsActive = 1 AND dep.IsActive = 1
              AND (@DepartmentId IS NULL OR doc.DepartmentId = @DepartmentId)
              AND (@SearchTerm IS NULL
                   OR doc.FirstName LIKE N'%' + @SearchTerm + N'%'
                   OR doc.LastName LIKE N'%' + @SearchTerm + N'%'
                   OR (doc.FirstName + N' ' + doc.LastName) LIKE N'%' + @SearchTerm + N'%'
                   OR doc.LicenseNumber LIKE N'%' + @SearchTerm + N'%'
                   OR dep.Name LIKE N'%' + @SearchTerm + N'%')
            ORDER BY dep.Name ASC, doc.LastName ASC, doc.FirstName ASC;";

            string? normalizedSearch = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();

            var doctors = await _unitOfWork.Connection.QueryAsync<Doctor, Department, Doctor>(
                sql,
                (doctor, department) =>
                {
                    doctor.Department = department;
                    return doctor;
                },
                param: new { DepartmentId = departmentId, SearchTerm = normalizedSearch },
                transaction: _unitOfWork.Transaction,
                splitOn: "Id");

            return doctors.ToList();
        }

        public async Task<IReadOnlyList<Doctor>> GetByDepartmentIdAsync(int departmentId)
        {
            const string sql = @"
            SELECT Id, DepartmentId, UserId, FirstName, LastName, Title,
                   LicenseNumber, Phone, Email, CreatedAt, UpdatedAt, IsActive
            FROM dbo.Doctors
            WHERE DepartmentId = @DepartmentId AND IsActive = 1
            ORDER BY LastName ASC, FirstName ASC;";

            var doctors = await _unitOfWork.Connection.QueryAsync<Doctor>(
                sql,
                param: new { DepartmentId = departmentId },
                transaction: _unitOfWork.Transaction);

            return doctors.ToList();
        }

        public async Task<Doctor?> GetByIdAsync(int id)
        {
            var sql = $@"
            {BaseDoctorWithDepartmentSelect}
            WHERE doc.Id = @Id AND doc.IsActive = 1 AND dep.IsActive = 1;";

            var doctors = await _unitOfWork.Connection.QueryAsync<Doctor, Department, Doctor>(
                sql,
                (doctor, department) =>
                {
                    doctor.Department = department;
                    return doctor;
                },
                param: new { Id = id },
                transaction: _unitOfWork.Transaction,
                splitOn: "Id");

            return doctors.FirstOrDefault();
        }

        public async Task<Doctor?> GetByUserIdAsync(string userId)
        {
            var sql = $@"
            {BaseDoctorWithDepartmentSelect}
            WHERE doc.UserId = @UserId AND doc.IsActive = 1 AND dep.IsActive = 1;";

            var doctors = await _unitOfWork.Connection.QueryAsync<Doctor, Department, Doctor>(
                sql,
                (doctor, department) =>
                {
                    doctor.Department = department;
                    return doctor;
                },
                param: new { UserId = userId },
                transaction: _unitOfWork.Transaction,
                splitOn: "Id");

            return doctors.FirstOrDefault();
        }

        public async Task<bool> ExistsByLicenseNumberAsync(string licenseNumber, int? excludeId = null)
        {
            const string sql = @"
            SELECT COUNT(1)
            FROM dbo.Doctors
            WHERE IsActive = 1
              AND LOWER(LicenseNumber) = LOWER(@LicenseNumber)
              AND (@ExcludeId IS NULL OR Id <> @ExcludeId);";

            var count = await _unitOfWork.Connection.ExecuteScalarAsync<int>(
                sql,
                param: new { LicenseNumber = licenseNumber.Trim(), ExcludeId = excludeId },
                transaction: _unitOfWork.Transaction);

            return count > 0;
        }

        public async Task<int> CreateAsync(Doctor doctor)
        {
            const string sql = @"
            INSERT INTO dbo.Doctors
                (DepartmentId, UserId, FirstName, LastName, Title, LicenseNumber, Phone, Email, CreatedAt, IsActive)
            OUTPUT INSERTED.Id
            VALUES
                (@DepartmentId, @UserId, @FirstName, @LastName, @Title, @LicenseNumber, @Phone, @Email, @CreatedAt, @IsActive);";

            var newId = await _unitOfWork.Connection.ExecuteScalarAsync<int>(
                sql,
                param: new
                {
                    doctor.DepartmentId,
                    doctor.UserId,
                    FirstName = doctor.FirstName.Trim(),
                    LastName = doctor.LastName.Trim(),
                    Title = doctor.Title.Trim(),
                    LicenseNumber = doctor.LicenseNumber.Trim(),
                    Phone = string.IsNullOrWhiteSpace(doctor.Phone) ? null : doctor.Phone.Trim(),
                    Email = string.IsNullOrWhiteSpace(doctor.Email) ? null : doctor.Email.Trim(),
                    doctor.CreatedAt,
                    doctor.IsActive
                },
                transaction: _unitOfWork.Transaction);

            return newId;
        }

        public async Task<bool> UpdateAsync(Doctor doctor)
        {
            const string sql = @"
            UPDATE dbo.Doctors
            SET DepartmentId  = @DepartmentId,
                UserId        = @UserId,
                FirstName     = @FirstName,
                LastName      = @LastName,
                Title         = @Title,
                LicenseNumber = @LicenseNumber,
                Phone         = @Phone,
                Email         = @Email,
                UpdatedAt     = @UpdatedAt
            WHERE Id = @Id AND IsActive = 1;";

            var affectedRows = await _unitOfWork.Connection.ExecuteAsync(
                sql,
                param: new
                {
                    doctor.Id,
                    doctor.DepartmentId,
                    doctor.UserId,
                    FirstName = doctor.FirstName.Trim(),
                    LastName = doctor.LastName.Trim(),
                    Title = doctor.Title.Trim(),
                    LicenseNumber = doctor.LicenseNumber.Trim(),
                    Phone = string.IsNullOrWhiteSpace(doctor.Phone) ? null : doctor.Phone.Trim(),
                    Email = string.IsNullOrWhiteSpace(doctor.Email) ? null : doctor.Email.Trim(),
                    UpdatedAt = DateTime.UtcNow
                },
                transaction: _unitOfWork.Transaction);

            return affectedRows > 0;
        }

        public async Task<bool> SoftDeleteAsync(int id)
        {
            const string sql = @"
            UPDATE dbo.Doctors
            SET IsActive = 0,
                UpdatedAt = @UpdatedAt
            WHERE Id = @Id AND IsActive = 1;";

            var affectedRows = await _unitOfWork.Connection.ExecuteAsync(
                sql,
                param: new { Id = id, UpdatedAt = DateTime.UtcNow },
                transaction: _unitOfWork.Transaction);

            return affectedRows > 0;
        }
    }
}
