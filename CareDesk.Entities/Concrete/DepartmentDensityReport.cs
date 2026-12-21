using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Entities.Concrete
{
    public class DepartmentDensityReport
    {
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; }= string.Empty;
        public int ActiveDoctorCount { get; set; }
        public int TotalAppointments { get; set; }
        public int ScheduledAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int CancelledAppointments { get; set; }
        public decimal CompletionRate { get; set; }
    }
}
