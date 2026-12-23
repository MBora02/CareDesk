using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.DataAccess.UnitOfWork;
using CareDesk.Entities.Concrete;
using CareDesk.Entities.Enums;
using Dapper;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace CareDesk.DataAccess.Repositories.Concrete
{
    public class ReportRepository : IReportRepository
    {
        private readonly IUnitOfWork _unitOfWork;
        public ReportRepository(IUnitOfWork unitOfWork)
        {
            ArgumentNullException.ThrowIfNull(unitOfWork);
            _unitOfWork = unitOfWork;
        }
        public async Task<IReadOnlyList<DepartmentDensityReport>> GetDepartmentDensityReportAsync(
        DateTime? startDate = null,
        DateTime? endDate = null)
        {
            const string storedProcedureName = "dbo.sp_GetDepartmentDensityReport";

            var rows = await _unitOfWork.Connection.QueryAsync<DepartmentDensityReport>(
                storedProcedureName,
                param: new
                {
                    StartDate = startDate?.Date,
                    EndDate = endDate?.Date
                },
                transaction: _unitOfWork.Transaction,
                commandType: CommandType.StoredProcedure);

            return rows.ToList();
        }

        public async Task<int> GetTodayAppointmentCountAsync()
        {
            const string sql = @"
            SELECT COUNT(1)
            FROM dbo.Appointments
            WHERE IsActive = 1
              AND AppointmentDate = CAST(GETDATE() AS DATE)
              AND Status <> @CancelledStatus;";

            return await _unitOfWork.Connection.ExecuteScalarAsync<int>(
                sql,
                param: new { CancelledStatus = (int)AppointmentStatus.Cancelled },
                transaction: _unitOfWork.Transaction);
        }
    }
}
