using CampusBorrowing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusBorrowing.Infrastructure.Persistence.Configurations;

public class BorrowingConfiguration : IEntityTypeConfiguration<Borrowing>
{
    public void Configure(EntityTypeBuilder<Borrowing> builder)
    {
        builder.ToTable("Borrowings");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedOnAdd();

        builder.Property(b => b.BorrowDate).IsRequired();
        builder.Property(b => b.ReturnDate)
            .HasColumnName("ExpectedReturnDate")
            .IsRequired();
        builder.Property(b => b.ReturnedAt);

        builder.Property(b => b.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne<Student>()
            .WithMany()
            .HasForeignKey(b => b.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Equipment>()
            .WithMany()
            .HasForeignKey(b => b.EquipmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(b => b.Status);

        builder.HasData(
        new
        {
            Id = 1,
            StudentId = 2,
            EquipmentId = 4,
            BorrowDate = new DateTime(2026, 10, 1),
            ReturnDate = new DateTime(2026, 10, 8),
            Status = BorrowingStatus.Active
        }
        );
    }
}