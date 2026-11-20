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

        // "timestamp without time zone": Npgsql rejects Kind=Local DateTime for timestamptz.
        builder.Property(b => b.BorrowDate)
            .HasColumnType("timestamp without time zone")
            .IsRequired();
        builder.Property(b => b.ReturnDate)
            .HasColumnName("ExpectedReturnDate")
            .HasColumnType("timestamp without time zone")
            .IsRequired();
        builder.Property(b => b.ReturnedAt)
            .HasColumnType("timestamp without time zone");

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