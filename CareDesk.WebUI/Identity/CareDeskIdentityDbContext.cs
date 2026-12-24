using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace CareDesk.WebUI.Identity
{
    public class CareDeskIdentityDbContext:IdentityDbContext<ApplicationUser>
    {
        public CareDeskIdentityDbContext(DbContextOptions<CareDeskIdentityDbContext> options)
        : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(u => u.FullName)
                      .HasMaxLength(120)
                      .IsRequired();
            });
        }
    }
}
