using CareDesk.Entities.Concrete;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.DataAccess.Repositories.Abstract
{
    public interface IReportRepository
    {
        Task<IReadOnlyList<DepartmentDensityReport>> GetDepartmentDensityReportAsync(
        DateTime? startDate = null,
        DateTime? endDate = null); 
        Task<int> GetTodayAppointmentCountAsync();
    }
}
