using CampusBorrowing.Domain;
using Microsoft.EntityFrameworkCore;

namespace CampusBorrowing.Infrastructure.Persistence;

public class CampusBorrowingDbContext : DbContext
{
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<Borrowing> Borrowings => Set<Borrowing>();

    public CampusBorrowingDbContext(DbContextOptions<CampusBorrowingDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CampusBorrowingDbContext).Assembly);
    }
}