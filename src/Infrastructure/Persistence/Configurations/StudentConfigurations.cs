using CampusBorrowing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusBorrowing.Infrastructure.Persistence.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedOnAdd();

        builder.Property(s => s.Name).IsRequired().HasMaxLength(100);
        builder.Property(s => s.StudentNumber).IsRequired().HasMaxLength(20);
        builder.Property(s => s.StudentNumberKey).IsRequired().HasMaxLength(20);
        builder.Property(s => s.ContactInfo).HasMaxLength(100);
        builder.Property(s => s.IsAllowedToBorrow).IsRequired();

        // BR-01 / BR-16: unique on the trimmed, case-insensitive key.
        builder.HasIndex(s => s.StudentNumberKey).IsUnique();
    }
}