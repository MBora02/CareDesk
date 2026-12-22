using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.DataAccess.UnitOfWork;
using CareDesk.Entities.Concrete;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace CareDesk.DataAccess.Repositories.Concrete
{
    public class DepartmentRepository : IDepartmentRepository
    {
        private readonly IUnitOfWork _unitOfWork;
        public DepartmentRepository(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        private SqlCommand CreateCommand(string sql)
        {
            var connection = (SqlConnection)_unitOfWork.Connection;
            var command = connection.CreateCommand();
            command.CommandText = sql;
            command.Transaction = (SqlTransaction?)_unitOfWork.Transaction;
            return command;
        }
        private static Department MapDepartment(SqlDataReader reader)
        {
            int descriptionOrdinal = reader.GetOrdinal("Description");
            int updatedAtOrdinal = reader.GetOrdinal("UpdatedAt");

            return new Department
            {
                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                Name = reader.GetString(reader.GetOrdinal("Name")),
                Description = reader.IsDBNull(descriptionOrdinal) ? null : reader.GetString(descriptionOrdinal),
                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
                UpdatedAt = reader.IsDBNull(updatedAtOrdinal) ? null : reader.GetDateTime(updatedAtOrdinal),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
            };
        }

        public async Task<IReadOnlyList<Department>> GetAllAsync(string? searchTerm = null)
        {
            const string sql = @"
            SELECT Id, Name, Description, CreatedAt, UpdatedAt, IsActive
            FROM dbo.Departments
            WHERE IsActive = 1
              AND (@SearchTerm IS NULL
                   OR Name LIKE N'%' + @SearchTerm + N'%'
                   OR Description LIKE N'%' + @SearchTerm + N'%')
            ORDER BY Name ASC;";

            using var command = CreateCommand(sql);

            object searchValue = string.IsNullOrWhiteSpace(searchTerm)
                ? DBNull.Value
                : searchTerm.Trim();

            command.Parameters.Add("@SearchTerm", SqlDbType.NVarChar, 100).Value = searchValue;

            var departments = new List<Department>();

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                departments.Add(MapDepartment(reader));
            }

            return departments;
        }

        public async Task<Department?> GetByIdAsync(int id)
        {
            const string sql = @"
            SELECT Id, Name, Description, CreatedAt, UpdatedAt, IsActive
            FROM dbo.Departments
            WHERE Id = @Id AND IsActive = 1;";

            using var command = CreateCommand(sql);
            command.Parameters.Add("@Id", SqlDbType.Int).Value = id;

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return MapDepartment(reader);
            }

            return null;
        }

        public async Task<bool> ExistsByNameAsync(string name, int? excludeId = null)
        {
            const string sql = @"
            SELECT COUNT(1)
            FROM dbo.Departments
            WHERE IsActive = 1
              AND LOWER(Name) = LOWER(@Name)
              AND (@ExcludeId IS NULL OR Id <> @ExcludeId);";

            using var command = CreateCommand(sql);
            command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = name.Trim();
            command.Parameters.Add("@ExcludeId", SqlDbType.Int).Value = (object?)excludeId ?? DBNull.Value;

            // ExecuteScalarAsync(): Tek bir hücre (COUNT sonucu) döndürür.
            var count = Convert.ToInt32(await command.ExecuteScalarAsync());
            return count > 0;
        }

        public async Task<int> CreateAsync(Department department)
        {
            const string sql = @"
            INSERT INTO dbo.Departments (Name, Description, CreatedAt, IsActive)
            OUTPUT INSERTED.Id
            VALUES (@Name, @Description, @CreatedAt, @IsActive);";

            using var command = CreateCommand(sql);
            command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = department.Name.Trim();
            command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value =
                string.IsNullOrWhiteSpace(department.Description) ? DBNull.Value : department.Description.Trim();
            command.Parameters.Add("@CreatedAt", SqlDbType.DateTime2).Value = department.CreatedAt;
            command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = department.IsActive;

            // OUTPUT INSERTED.Id tek bir sayı döndürdüğü için ExecuteScalarAsync kullanıyoruz.
            var newId = Convert.ToInt32(await command.ExecuteScalarAsync());
            return newId;
        }

        public async Task<bool> UpdateAsync(Department department)
        {
            const string sql = @"
            UPDATE dbo.Departments
            SET Name = @Name,
                Description = @Description,
                UpdatedAt = @UpdatedAt
            WHERE Id = @Id AND IsActive = 1;";

            using var command = CreateCommand(sql);
            command.Parameters.Add("@Id", SqlDbType.Int).Value = department.Id;
            command.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = department.Name.Trim();
            command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value =
                string.IsNullOrWhiteSpace(department.Description) ? DBNull.Value : department.Description.Trim();
            command.Parameters.Add("@UpdatedAt", SqlDbType.DateTime2).Value = DateTime.UtcNow;

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }

        public async Task<bool> SoftDeleteAsync(int id)
        {
            const string sql = @"
            UPDATE dbo.Departments
            SET IsActive = 0,
                UpdatedAt = @UpdatedAt
            WHERE Id = @Id AND IsActive = 1;";

            using var command = CreateCommand(sql);
            command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
            command.Parameters.Add("@UpdatedAt", SqlDbType.DateTime2).Value = DateTime.UtcNow;

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }
    }
}
