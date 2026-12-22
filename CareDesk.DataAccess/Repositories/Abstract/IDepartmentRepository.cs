using CareDesk.Entities.Concrete;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.DataAccess.Repositories.Abstract
{
    public interface IDepartmentRepository
    {
        Task<IReadOnlyList<Department>> GetAllAsync(string? searchTerm = null);
        Task<Department?> GetByIdAsync(int id);
        Task<bool> ExistsByNameAsync(string name, int? excludeId = null);
        Task<int> CreateAsync(Department department);
        Task<bool> UpdateAsync(Department department);
        Task<bool> SoftDeleteAsync(int id);
    }
}
