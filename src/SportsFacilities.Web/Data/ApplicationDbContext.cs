using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<AdminAccount> AdminAccounts => Set<AdminAccount>();
    public DbSet<Facility> Facilities => Set<Facility>();
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<Pricing> Pricings => Set<Pricing>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<MembershipPlan> MembershipPlans => Set<MembershipPlan>();
    public DbSet<MembershipApplication> MembershipApplications => Set<MembershipApplication>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<FamilyMember> FamilyMembers => Set<FamilyMember>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<StaffListingPermission> StaffListingPermissions => Set<StaffListingPermission>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ListingTimeSlot> ListingTimeSlots => Set<ListingTimeSlot>();
    public DbSet<Attendance> Attendances => Set<Attendance>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<AdminAccount>()
            .HasIndex(a => a.Email)
            .IsUnique();

        modelBuilder.Entity<Facility>()
            .HasOne(f => f.ChiefAccount)
            .WithMany()
            .HasForeignKey(f => f.ChiefAccountId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Listing>()
            .HasOne(l => l.Facility)
            .WithMany(f => f.Listings)
            .HasForeignKey(l => l.FacilityId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Pricing>()
            .HasOne(p => p.Listing)
            .WithMany()
            .HasForeignKey(p => p.ListingId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Pricing>()
            .Property(p => p.Price)
            .HasPrecision(10, 2);

        modelBuilder.Entity<Booking>()
            .HasOne(b => b.User)
            .WithMany()
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Booking>()
            .HasOne(b => b.Listing)
            .WithMany()
            .HasForeignKey(b => b.ListingId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Booking>()
            .HasOne(b => b.CreatedByAdmin)
            .WithMany()
            .HasForeignKey(b => b.CreatedById)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Booking>()
            .Property(b => b.Price)
            .HasPrecision(10, 2);

        modelBuilder.Entity<MembershipPlan>()
            .Property(p => p.BasePrice)
            .HasPrecision(10, 2);

        modelBuilder.Entity<MembershipApplication>()
            .HasOne(a => a.User)
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MembershipApplication>()
            .HasOne(a => a.Plan)
            .WithMany()
            .HasForeignKey(a => a.PlanId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MembershipApplication>()
            .HasOne(a => a.ReviewedByAdmin)
            .WithMany()
            .HasForeignKey(a => a.ReviewedByAdminId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Document>()
            .HasOne(d => d.Application)
            .WithMany(a => a.Documents)
            .HasForeignKey(d => d.ApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Document>()
            .HasOne(d => d.VerifiedByAdmin)
            .WithMany()
            .HasForeignKey(d => d.VerifiedByAdminId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Membership>()
            .HasIndex(m => m.MemberIdCode)
            .IsUnique();
        modelBuilder.Entity<Membership>()
            .HasOne(m => m.User)
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Membership>()
            .HasOne(m => m.Plan)
            .WithMany()
            .HasForeignKey(m => m.PlanId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<FamilyMember>()
            .HasIndex(f => f.MemberCardCode)
            .IsUnique();
        modelBuilder.Entity<FamilyMember>()
            .HasOne(f => f.Membership)
            .WithMany()
            .HasForeignKey(f => f.MembershipId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AdminAccount>()
            .HasOne(a => a.ChiefAdmin)
            .WithMany()
            .HasForeignKey(a => a.ChiefAdminId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<Payment>()
            .HasOne(p => p.User)
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Payment>()
            .HasOne(p => p.RecordedByAdmin)
            .WithMany()
            .HasForeignKey(p => p.RecordedByAdminId)
            .OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Payment>()
            .Property(p => p.Amount)
            .HasPrecision(10, 2);

        modelBuilder.Entity<StaffListingPermission>()
            .HasOne(s => s.StaffAdmin)
            .WithMany()
            .HasForeignKey(s => s.StaffAdminId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<StaffListingPermission>()
            .HasOne(s => s.Listing)
            .WithMany()
            .HasForeignKey(s => s.ListingId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<StaffListingPermission>()
            .HasIndex(s => new { s.StaffAdminId, s.ListingId })
            .IsUnique();

        modelBuilder.Entity<ListingTimeSlot>()
            .HasOne(t => t.Listing)
            .WithMany()
            .HasForeignKey(t => t.ListingId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Attendance>()
            .HasOne(a => a.StaffAccount)
            .WithMany()
            .HasForeignKey(a => a.StaffAccountId)
            .OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Attendance>()
            .HasIndex(a => new { a.StaffAccountId, a.Date })
            .IsUnique();
    }
}
