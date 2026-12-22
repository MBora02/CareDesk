using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.DataAccess.UnitOfWork;
using CareDesk.Entities.Concrete;
using Dapper;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.DataAccess.Repositories.Concrete
{
    public class PatientRepository : IPatientRepository
    {
        private readonly IUnitOfWork _unitOfWork;
        private const string PatientColumns = @"
        Id, UserId, FirstName, LastName, IdentityNumber,
        DateOfBirth, Phone, Email, Address,
        CreatedAt, UpdatedAt, IsActive";
        public PatientRepository(IUnitOfWork unitOfWork)
        {
            ArgumentNullException.ThrowIfNull(unitOfWork);
            _unitOfWork = unitOfWork;
        }

        public async Task<IReadOnlyList<Patient>> GetAllAsync(string? searchTerm = null)
        {
            var sql = $@"
            SELECT {PatientColumns}
            FROM dbo.Patients
            WHERE IsActive = 1
              AND (@SearchTerm IS NULL
                   OR FirstName LIKE N'%' + @SearchTerm + N'%'
                   OR LastName LIKE N'%' + @SearchTerm + N'%'
                   OR (FirstName + N' ' + LastName) LIKE N'%' + @SearchTerm + N'%'
                   OR IdentityNumber LIKE '%' + @SearchTerm + '%'
                   OR Phone LIKE N'%' + @SearchTerm + N'%')
            ORDER BY LastName ASC, FirstName ASC;";

            string? normalizedSearch = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();

            var patients = await _unitOfWork.Connection.QueryAsync<Patient>(
                sql,
                param: new { SearchTerm = normalizedSearch },
                transaction: _unitOfWork.Transaction);

            return patients.ToList();
        }

        public async Task<Patient?> GetByIdAsync(int id)
        {
            var sql = $@"
            SELECT {PatientColumns}
            FROM dbo.Patients
            WHERE Id = @Id AND IsActive = 1;";

            return await _unitOfWork.Connection.QueryFirstOrDefaultAsync<Patient>(
                sql,
                param: new { Id = id },
                transaction: _unitOfWork.Transaction);
        }

        public async Task<Patient?> GetByUserIdAsync(string userId)
        {
            var sql = $@"
            SELECT {PatientColumns}
            FROM dbo.Patients
            WHERE UserId = @UserId AND IsActive = 1;";

            return await _unitOfWork.Connection.QueryFirstOrDefaultAsync<Patient>(
                sql,
                param: new { UserId = userId },
                transaction: _unitOfWork.Transaction);
        }

        public async Task<bool> ExistsByIdentityNumberAsync(string identityNumber, int? excludeId = null)
        {
            const string sql = @"
            SELECT COUNT(1)
            FROM dbo.Patients
            WHERE IsActive = 1
              AND IdentityNumber = @IdentityNumber
              AND (@ExcludeId IS NULL OR Id <> @ExcludeId);";

            var count = await _unitOfWork.Connection.ExecuteScalarAsync<int>(
                sql,
                param: new { IdentityNumber = identityNumber.Trim(), ExcludeId = excludeId },
                transaction: _unitOfWork.Transaction);

            return count > 0;
        }

        public async Task<int> CreateAsync(Patient patient)
        {
            const string sql = @"
            INSERT INTO dbo.Patients
                (UserId, FirstName, LastName, IdentityNumber, DateOfBirth, Phone, Email, Address, CreatedAt, IsActive)
            OUTPUT INSERTED.Id
            VALUES
                (@UserId, @FirstName, @LastName, @IdentityNumber, @DateOfBirth, @Phone, @Email, @Address, @CreatedAt, @IsActive);";

            var newId = await _unitOfWork.Connection.ExecuteScalarAsync<int>(
                sql,
                param: new
                {
                    patient.UserId,
                    FirstName = patient.FirstName.Trim(),
                    LastName = patient.LastName.Trim(),
                    IdentityNumber = patient.IdentityNumber.Trim(),
                    DateOfBirth = patient.DateOfBirth.Date,
                    Phone = string.IsNullOrWhiteSpace(patient.Phone) ? null : patient.Phone.Trim(),
                    Email = string.IsNullOrWhiteSpace(patient.Email) ? null : patient.Email.Trim(),
                    Address = string.IsNullOrWhiteSpace(patient.Address) ? null : patient.Address.Trim(),
                    patient.CreatedAt,
                    patient.IsActive
                },
                transaction: _unitOfWork.Transaction);

            return newId;
        }

        public async Task<bool> UpdateAsync(Patient patient)
        {
            const string sql = @"
            UPDATE dbo.Patients
            SET UserId         = @UserId,
                FirstName      = @FirstName,
                LastName       = @LastName,
                IdentityNumber = @IdentityNumber,
                DateOfBirth    = @DateOfBirth,
                Phone          = @Phone,
                Email          = @Email,
                Address        = @Address,
                UpdatedAt      = @UpdatedAt
            WHERE Id = @Id AND IsActive = 1;";

            var affectedRows = await _unitOfWork.Connection.ExecuteAsync(
                sql,
                param: new
                {
                    patient.Id,
                    patient.UserId,
                    FirstName = patient.FirstName.Trim(),
                    LastName = patient.LastName.Trim(),
                    IdentityNumber = patient.IdentityNumber.Trim(),
                    DateOfBirth = patient.DateOfBirth.Date,
                    Phone = string.IsNullOrWhiteSpace(patient.Phone) ? null : patient.Phone.Trim(),
                    Email = string.IsNullOrWhiteSpace(patient.Email) ? null : patient.Email.Trim(),
                    Address = string.IsNullOrWhiteSpace(patient.Address) ? null : patient.Address.Trim(),
                    UpdatedAt = DateTime.UtcNow
                },
                transaction: _unitOfWork.Transaction);

            return affectedRows > 0;
        }

        public async Task<bool> SoftDeleteAsync(int id)
        {
            const string sql = @"
            UPDATE dbo.Patients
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
