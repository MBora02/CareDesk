using CareDesk.Business.Common;
using CareDesk.Entities.Concrete;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Business.Services.Abstract
{
    public interface IDoctorService
    {
        Task<IReadOnlyList<Doctor>> GetAllAsync(int? departmentId = null, string? searchTerm = null);

        Task<IReadOnlyList<Doctor>> GetByDepartmentIdAsync(int departmentId);

        Task<Doctor?> GetByIdAsync(int id);

        Task<Doctor?> GetByUserIdAsync(string userId);

        Task<ServiceResult<int>> CreateAsync(Doctor doctor);

        Task<ServiceResult> UpdateAsync(Doctor doctor);

        Task<ServiceResult> DeleteAsync(int id);
    }
}
