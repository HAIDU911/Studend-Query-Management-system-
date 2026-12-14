using Microsoft.EntityFrameworkCore;
using SQMS.Models;

namespace SQMS.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    /// <summary>
    /// True when the connection string points at a SQLite file instead of SQL Server.
    /// Only the provider setup differs; models, seeding and rules are shared.
    /// </summary>
    public static bool IsSqlite(string? connectionString) =>
        connectionString != null &&
        connectionString.Contains(".db", StringComparison.OrdinalIgnoreCase) &&
        (connectionString.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase) ||
         connectionString.StartsWith("Filename=", StringComparison.OrdinalIgnoreCase));

    public DbSet<User> Users => Set<User>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<QueryCategory> QueryCategories => Set<QueryCategory>();
    public DbSet<StudentQuery> Queries => Set<StudentQuery>();
    public DbSet<QueryResponse> QueryResponses => Set<QueryResponse>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(u => u.Email).IsUnique();
            // SQL Server needs the filter to allow many NULL registration numbers;
            // SQLite already treats NULLs as distinct in a unique index.
            if (Database.IsSqlServer())
            {
                e.HasIndex(u => u.RegistrationNo).IsUnique().HasFilter("[RegistrationNo] IS NOT NULL");
            }
            else
            {
                e.HasIndex(u => u.RegistrationNo).IsUnique();
            }
            e.HasOne(u => u.Department).WithMany(d => d.Staff)
                .HasForeignKey(u => u.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Department>(e =>
        {
            e.ToTable("Departments");
            e.HasIndex(d => d.Name).IsUnique();
        });

        modelBuilder.Entity<QueryCategory>(e =>
        {
            e.ToTable("QueryCategories");
            e.HasIndex(c => c.Name).IsUnique();
            e.HasOne(c => c.DefaultDepartment).WithMany(d => d.Categories)
                .HasForeignKey(c => c.DefaultDepartmentId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StudentQuery>(e =>
        {
            e.ToTable("Queries");
            e.Property(q => q.Status).HasConversion<string>().HasMaxLength(20);

            // Restrict everywhere: SQL Server rejects multiple cascade paths, and
            // deleting a user/department must never silently wipe query history.
            e.HasOne(q => q.Student).WithMany().HasForeignKey(q => q.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(q => q.Category).WithMany(c => c.Queries).HasForeignKey(q => q.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(q => q.Department).WithMany(d => d.Queries).HasForeignKey(q => q.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(q => q.AssignedStaff).WithMany().HasForeignKey(q => q.AssignedStaffId).OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(q => q.StudentId);
            e.HasIndex(q => new { q.DepartmentId, q.Status });
        });

        modelBuilder.Entity<QueryResponse>(e =>
        {
            e.ToTable("QueryResponses");
            // Deleting a query removes its conversation with it.
            e.HasOne(r => r.Query).WithMany(q => q.Responses).HasForeignKey(r => r.QueryId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.Responder).WithMany().HasForeignKey(r => r.ResponderId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
