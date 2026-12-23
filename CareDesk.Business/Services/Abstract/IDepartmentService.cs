using CareDesk.Business.Common;
using CareDesk.Entities.Concrete;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Business.Services.Abstract
{
    public interface IDepartmentService
    {
        Task<IReadOnlyList<Department>> GetAllAsync(string? searchTerm = null);
        Task<Department?> GetByIdAsync(int id);
        Task<ServiceResult<int>> CreateAsync(Department department);
        Task<ServiceResult> UpdateAsync(Department department);
        Task<ServiceResult> DeleteAsync(int id);
    }
}
