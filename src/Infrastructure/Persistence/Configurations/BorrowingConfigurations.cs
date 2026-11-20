using CampusBorrowing.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusBorrowing.Infrastructure.Persistence.Configurations;

public class BorrowingConfiguration : IEntityTypeConfiguration<Borrowing>
{
    public void Configure(EntityTypeBuilder<Borrowing> builder)
    {
        // BR-11 / BR-16: the database itself rejects an expected return date that is not later.
        builder.ToTable("Borrowings", t =>
            t.HasCheckConstraint("CK_Borrowings_ReturnAfterBorrow", "\"ExpectedReturnDate\" > \"BorrowDate\""));

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedOnAdd();

        // Local calendar dates (BR-11, BR-13) stored as PostgreSQL "date".
        builder.Property(b => b.BorrowDate)
            .HasColumnType("date")
            .IsRequired();
        builder.Property(b => b.ReturnDate)
            .HasColumnName("ExpectedReturnDate")
            .HasColumnType("date")
            .IsRequired();
        builder.Property(b => b.ReturnedAt)
            .HasColumnType("date");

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

        // BR-10 / BR-16: at most one ACTIVE borrowing per item, enforced by PostgreSQL.
        builder.HasIndex(b => b.EquipmentId)
            .IsUnique()
            .HasDatabaseName("UX_Borrowings_ActiveEquipment")
            .HasFilter("\"Status\" = 'Active'");
    }
}