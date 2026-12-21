using CareDesk.Entities.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace CareDesk.Entities.Concrete
{
    public class Patient : BaseEntity
    {
        public string? UserId { get; set; }
        public string FirstName { get; set; }=string.Empty;
        public string LastName { get; set; }=string.Empty;
        public string IdentityNumber { get; set; }= string.Empty;
        public DateTime DateOfBirth { get; set; }
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string FullName => $"{FirstName} {LastName}".Trim();
    }
}
