using CareDesk.Entities.Concrete;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.DataAccess.Repositories.Abstract
{
    public interface IDoctorRepository
    {
        Task<IReadOnlyList<Doctor>> GetAllAsync(int? departmentId = null, string? searchTerm = null);
        Task<IReadOnlyList<Doctor>> GetByDepartmentIdAsync(int departmentId);
        Task<Doctor?> GetByIdAsync(int id);
        Task<Doctor?> GetByUserIdAsync(string userId);
        Task<bool> ExistsByLicenseNumberAsync(string licenseNumber, int? excludeId = null);
        Task<int> CreateAsync(Doctor doctor);
        Task<bool> UpdateAsync(Doctor doctor);
        Task<bool> SoftDeleteAsync(int id);
    }
}
