using CareDesk.Entities.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Entities.Concrete
{
    public class Prescription:BaseEntity
    {
        public string Diagnosis { get; set; }= string.Empty;
        public string Medications { get; set; }=String.Empty;
        public string? Notes { get; set; }
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow; 
        public int AppointmentId { get; set; }
        public Appointment? Appointment { get; set; }
    }
}
