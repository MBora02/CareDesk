using CareDesk.Business.Services.Abstract;
using CareDesk.Business.Services.Concrete;
using CareDesk.DataAccess.Extensions;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Business.Extensions
{
    public static class BusinessServiceRegistration
    {
        public static IServiceCollection AddBusinessServices(
        this IServiceCollection services,
        string connectionString)
        {
            services.AddDataAccessServices(connectionString);

            services.AddScoped<IDepartmentService, DepartmentService>();
            services.AddScoped<IDoctorService, DoctorService>();
            services.AddScoped<IPatientService, PatientService>();
            services.AddScoped<IAppointmentService, AppointmentService>();
            services.AddScoped<IPrescriptionService, PrescriptionService>();
            services.AddScoped<IReportService, ReportService>();

            return services;
        }
    }
}
