using CareDesk.Business.Common;
using CareDesk.Entities.Concrete;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Business.Services.Abstract
{
    public interface IPatientService
    {
        Task<IReadOnlyList<Patient>> GetAllAsync(string? searchTerm = null);
        Task<Patient?> GetByIdAsync(int id);
        Task<Patient?> GetByUserIdAsync(string userId);
        Task<ServiceResult<int>> CreateAsync(Patient patient);
        Task<ServiceResult> UpdateAsync(Patient patient);
        Task<ServiceResult> DeleteAsync(int id);
    }
}
