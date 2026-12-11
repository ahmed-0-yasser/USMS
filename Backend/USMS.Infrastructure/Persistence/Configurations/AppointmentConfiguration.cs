
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using USMS.Core.Entities;

namespace USMS.Infrastructure.Persistence.Configurations
{
    public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
    {
        public void Configure(EntityTypeBuilder<Appointment> builder)
        {
            builder.HasKey(a => a.Id);

            builder.Property(a => a.AppointmentSlotId)
                .IsRequired();

            builder.Property(a => a.StudentId)
                .IsRequired();

            builder.Property(a => a.BookedAt)
                .IsRequired();

            builder.Property(a => a.Status)
                .IsRequired()
                .HasMaxLength(50)
                .HasDefaultValue("Booked");

            // A student cannot hold two active bookings for the same slot (FR-041, BR-13).
            // The filter uses SQL Server syntax; cancelled bookings are excluded so a student can book again.
            builder.HasIndex(a => new { a.AppointmentSlotId, a.StudentId })
                .IsUnique()
                .HasFilter("[Status] <> 'Cancelled'");

            builder.HasOne(a => a.Student)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(a => a.AppointmentSlot)
                .WithMany(slot => slot.Appointments)
                .HasForeignKey(a => a.AppointmentSlotId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
