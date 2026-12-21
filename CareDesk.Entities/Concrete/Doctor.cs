using CareDesk.Entities.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Entities.Concrete
{
    public class Doctor : BaseEntity
    {
        public string? UserId { get; set; }
        public string FirstName { get; set; }= string.Empty;
        public string LastName { get; set; }= string.Empty;
        public string Title { get; set; } = "Dr.";
        public string LicenseNumber { get; set; }=string.Empty;
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public int DepartmentId { get; set; }
        public Department? Department { get; set; }
        public string FullName => $"{Title} {FirstName} {LastName}".Trim();
    }
}
