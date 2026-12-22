using CareDesk.Entities.Concrete;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.DataAccess.Repositories.Abstract
{
    public interface IPatientRepository
    {
        Task<IReadOnlyList<Patient>> GetAllAsync(string? searchTerm = null);

        Task<Patient?> GetByIdAsync(int id);

        Task<Patient?> GetByUserIdAsync(string userId);

        Task<bool> ExistsByIdentityNumberAsync(string identityNumber, int? excludeId = null);

        Task<int> CreateAsync(Patient patient);

        Task<bool> UpdateAsync(Patient patient);

        Task<bool> SoftDeleteAsync(int id);
    }
}
