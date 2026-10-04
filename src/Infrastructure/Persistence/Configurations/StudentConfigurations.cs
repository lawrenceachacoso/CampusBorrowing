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

        builder.Property(s => s.StudentNumber).IsRequired().HasMaxLength(20);
        builder.HasIndex(s => s.StudentNumber).IsUnique();

        builder.Property(s => s.Name).IsRequired().HasMaxLength(100);
        builder.Property(s => s.IsAllowedToBorrow).IsRequired();

         builder.HasData(                                    // <- new block goes here
        new { Id = 1, StudentNumber = "2023-0001", Name = "Juan Dela Cruz", IsAllowedToBorrow = true },
        new { Id = 2, StudentNumber = "2023-0002", Name = "Maria Santos", IsAllowedToBorrow = true },
        new { Id = 3, StudentNumber = "2023-0003", Name = "Pedro Reyes", IsAllowedToBorrow = false }
    );
    }

    
}