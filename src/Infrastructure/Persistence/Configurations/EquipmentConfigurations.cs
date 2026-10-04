using CampusBorrowing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusBorrowing.Infrastructure.Persistence.Configurations;

public class EquipmentConfiguration : IEntityTypeConfiguration<Equipment>
{
    public void Configure(EntityTypeBuilder<Equipment> builder)
    {
        builder.ToTable("Equipment");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedOnAdd();

        builder.Property(e => e.Name).IsRequired().HasMaxLength(100);
        builder.Property(e => e.Type).IsRequired().HasMaxLength(50);
        builder.Property(e => e.Availability).IsRequired();

        builder.HasIndex(e => e.Type);
        builder.HasIndex(e => e.Availability);

        builder.HasData(
        new { Id = 1, Name = "Digital Multimeter", Type = "Measurement", Availability = true },
        new { Id = 2, Name = "Oscilloscope", Type = "Measurement", Availability = true },
        new { Id = 3, Name = "Soldering Iron", Type = "Tools", Availability = true },
        new { Id = 4, Name = "Function Generator", Type = "Measurement", Availability = false },
        new { Id = 5, Name = "Laptop 01", Type = "Computing", Availability = true }
        );
    }
}