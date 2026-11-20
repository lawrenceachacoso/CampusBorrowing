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

        builder.Property(e => e.Identifier).IsRequired().HasMaxLength(50);
        builder.Property(e => e.IdentifierKey).IsRequired().HasMaxLength(50);
        builder.Property(e => e.Name).IsRequired().HasMaxLength(100);
        builder.Property(e => e.Type).HasMaxLength(50);
        builder.Property(e => e.Description).HasMaxLength(500);
        builder.Property(e => e.Availability).IsRequired();

        // BR-05 / BR-16: unique on the trimmed, case-insensitive key.
        builder.HasIndex(e => e.IdentifierKey).IsUnique();
        builder.HasIndex(e => e.Type);
        builder.HasIndex(e => e.Availability);
    }
}