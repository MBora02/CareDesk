using CareDesk.Business.Common;
using CareDesk.Business.Services.Abstract;
using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.Entities.Concrete;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Business.Services.Concrete
{
    public class ReportService:IReportService
    {
        private readonly IReportRepository _reportRepository;
        public ReportService(IReportRepository reportRepository)
        {
            ArgumentNullException.ThrowIfNull(reportRepository);
            _reportRepository = reportRepository;
        }
        public async Task<ServiceResult<IReadOnlyList<DepartmentDensityReport>>> GetDepartmentDensityReportAsync(
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            if (startDate.HasValue && endDate.HasValue && startDate.Value.Date > endDate.Value.Date)
            {
                return ServiceResult<IReadOnlyList<DepartmentDensityReport>>.Fail(
                    "Başlangıç tarihi, bitiş tarihinden sonra olamaz.");
            }
            var reportRows = await _reportRepository.GetDepartmentDensityReportAsync(startDate, endDate);

            return ServiceResult<IReadOnlyList<DepartmentDensityReport>>.Ok(reportRows);
        }

        public Task<int> GetTodayAppointmentCountAsync()
        {
            return _reportRepository.GetTodayAppointmentCountAsync();
        }
    }
}

