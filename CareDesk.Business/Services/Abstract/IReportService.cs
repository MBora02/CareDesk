using CareDesk.Business.Common;
using CareDesk.Entities.Concrete;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Business.Services.Abstract
{
    public interface IReportService
    {
        Task<ServiceResult<IReadOnlyList<DepartmentDensityReport>>> GetDepartmentDensityReportAsync(
        DateTime? startDate = null,
        DateTime? endDate = null);
        Task<int> GetTodayAppointmentCountAsync();
    }
}
