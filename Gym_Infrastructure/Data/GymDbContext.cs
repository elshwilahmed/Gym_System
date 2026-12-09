using Gym_Core.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Gym_Infrastructure.Data
{
    public class GymDbContext : IdentityDbContext<AppUser, IdentityRole<int>, int>
    {
        public GymDbContext(DbContextOptions<GymDbContext> options) : base(options)
        {
        }

        public DbSet<Member> Members { get; set; }
        public DbSet<Attendance> Attendances { get; set; }
        public DbSet<Subscription> Subscriptions { get; set; }
        public DbSet<MembershipPlan> MembershipPlans { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<StaffProfile> StaffProfiles { get; set; }
        public DbSet<StaffAttendance> StaffAttendances { get; set; }
        public DbSet<StaffAdvance> StaffAdvances { get; set; }
        public DbSet<PayrollRun> PayrollRuns { get; set; }
        public DbSet<PayrollAdjustment> PayrollAdjustments { get; set; }
        public DbSet<Expense> Expenses { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            foreach (var property in builder.Model
                .GetEntityTypes()
                .SelectMany(t => t.GetProperties())
                .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
            {
                property.SetPrecision(18);
                property.SetScale(2);
            }

          /*  // منع Multiple Cascade Paths في SQL Server
            foreach (var foreignKey in builder.Model
                .GetEntityTypes()
                .SelectMany(t => t.GetForeignKeys())
                .Where(fk => fk.DeleteBehavior == DeleteBehavior.Cascade
                          && fk.DeclaringEntityType.ClrType != typeof(PayrollAdjustment)))
            {
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
            }
          */
            builder.Entity<Member>()
                .Property(m => m.FullName)
                .HasComputedColumnSql("CONCAT_WS(' ', [FirstName], NULLIF([MiddleName], ''), [LastName])");

            builder.Entity<Member>().HasIndex(m => m.Phone).IsUnique();
            builder.Entity<MembershipPlan>().HasIndex(p => p.Name).IsUnique();
            builder.Entity<RefreshToken>().HasIndex(r => r.TokenHash).IsUnique();
            builder.Entity<StaffProfile>().HasIndex(p => p.UserId).IsUnique();
            builder.Entity<StaffAttendance>().HasIndex(a => new { a.UserId, a.WorkDate }).IsUnique();
            builder.Entity<PayrollRun>().HasIndex(p => new { p.UserId, p.Year, p.Month }).IsUnique();

            builder.Entity<Attendance>()
                .HasOne(a => a.Subscription)
                .WithMany(s => s.Attendances)
                .HasForeignKey(a => a.SubscriptionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<StaffProfile>()
                .HasOne(p => p.User)
                .WithOne(u => u.StaffProfile)
                .HasForeignKey<StaffProfile>(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<StaffAttendance>()
                .HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<StaffAdvance>()
                .HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PayrollRun>()
                .HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PayrollAdjustment>()
                .HasOne(a => a.PayrollRun)
                .WithMany(p => p.Adjustments)
                .HasForeignKey(a => a.PayrollRunId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<IdentityRole<int>>().HasData(
                new IdentityRole<int>()
                {
                    Id = 1,
                    Name = "Admin",
                    NormalizedName = "ADMIN",
                    ConcurrencyStamp = "1",
                },
                new IdentityRole<int>()
                {
                    Id = 2,
                    Name = "Receptionist",
                    NormalizedName = "RECEPTIONIST",
                    ConcurrencyStamp = "2"
                }
            );
        }
    }
}