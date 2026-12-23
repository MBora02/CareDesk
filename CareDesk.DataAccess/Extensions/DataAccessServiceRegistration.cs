using CareDesk.DataAccess.Context;
using CareDesk.DataAccess.Repositories.Abstract;
using CareDesk.DataAccess.Repositories.Concrete;
using CareDesk.DataAccess.UnitOfWork;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.DataAccess.Extensions
{
    public static class DataAccessServiceRegistration
    {
        public static IServiceCollection AddDataAccessServices(this IServiceCollection services, string connectionString)
        {
            ArgumentException.ThrowIfNullOrEmpty(connectionString);
            services.AddSingleton<IDbConnectionFactory>(_ => new SqlConnectionFactory(connectionString));
            services.AddScoped<IUnitOfWork, CareDesk.DataAccess.UnitOfWork.UnitOfWork>();

            services.AddScoped<IDepartmentRepository, DepartmentRepository>();
            services.AddScoped<IDoctorRepository, DoctorRepository>();
            services.AddScoped<IPatientRepository, PatientRepository>();
            services.AddScoped<IAppointmentRepository, AppointmentRepository>();
            services.AddScoped<IPrescriptionRepository, PrescriptionRepository>();
            services.AddScoped<IReportRepository, ReportRepository>();
            return services;
        }
    }
}
