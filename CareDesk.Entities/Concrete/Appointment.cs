using CareDesk.Entities.Common;
using CareDesk.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Entities.Concrete
{
    public class Appointment : BaseEntity
    {
        public DateTime AppointmentDate { get; set; }
        public TimeSpan AppointmentTime { get; set; }
        public AppointmentStatus Status { get; set; } = AppointmentStatus.Scheduled;
        public string? Complaint { get; set; }
        public int PatientId { get; set; }
        public int DoctorId { get; set; }
        public Patient? Patient { get; set; }
        public Doctor? Doctor { get; set; }
        public DateTime AppointmentDateTime => AppointmentDate.Date+AppointmentTime;
    }
}
