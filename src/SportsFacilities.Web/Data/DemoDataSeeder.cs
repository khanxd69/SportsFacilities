using Microsoft.AspNetCore.Identity;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data.Entities;
using SportsFacilities.Web.Services;

namespace SportsFacilities.Web.Data;

public static class DemoDataSeeder
{
    // Called within the startup seed transaction, after the catalog and first admin exist.
    public static void Seed(ApplicationDbContext db, IConfiguration configuration)
    {
        if (db.Users.Any() || db.AdminAccounts.Any(a => a.Role != AdminRole.SoSports))
            return;

        var today = DateOnly.FromDateTime(DateTime.Today);
        var chief = CreateAdmin("Amina Demo", "chief@example.test", AdminRole.Chief, Password("Chief"));
        var staff = CreateAdmin("Bilal Demo", "staff@example.test", AdminRole.Staff, Password("Staff"));
        staff.ChiefAdmin = chief;
        db.AdminAccounts.AddRange(chief, staff);
        foreach (var facility in db.Facilities.Where(f => f.CoveredByMembership == MembershipType.Gymnasium))
            facility.ChiefAccount = chief;

        var badminton = db.Listings.Single(l => l.Name == "Badminton");
        db.StaffListingPermissions.Add(new StaffListingPermission { StaffAdmin = staff, Listing = badminton });
        db.Attendances.Add(new Attendance { StaffAccount = staff, Date = today, CheckInTime = DateTime.UtcNow });

        var customerPassword = Password("Customer");
        var officer = CreateCustomer("Sara Demo", "officer@example.test", CustomerCategory.Officer, customerPassword);
        officer.PNumber = "DEMO-001";
        officer.Designation = "Officer";
        var civilian = CreateCustomer("Omar Demo", "civilian@example.test", CustomerCategory.Civilian, customerPassword);
        db.Users.AddRange(officer, civilian);

        var plan = db.MembershipPlans.Single(p => p.Type == MembershipType.Gymnasium);
        var membership = new Membership
        {
            User = officer, Plan = plan, MemberIdCode = MemberIdGenerator.NextMembershipCode(db),
            StartDate = today, ExpiryDate = today.AddMonths(plan.DurationMonths),
            Status = MembershipStatus.Active, IsFamilyEnabled = true
        };
        db.Memberships.Add(membership);
        db.MembershipApplications.Add(new MembershipApplication
        {
            User = officer, Plan = plan, Status = MembershipApplicationStatus.Approved,
            ReviewedByAdmin = chief, ReviewedAt = DateTime.UtcNow
        });
        db.FamilyMembers.Add(new FamilyMember
        {
            Membership = membership, Name = "Noor Demo", Relationship = FamilyRelationship.Daughter,
            MemberCardCode = MemberIdGenerator.NextFamilyCardCode(db)
        });

        var slot = db.ListingTimeSlots.Where(t => t.ListingId == badminton.Id && t.IsActive)
            .OrderBy(t => t.StartTime).First();
        Booking BookingFor(User customer, int daysAhead) => new()
        {
            User = customer, Listing = badminton, UserCategory = customer.Category,
            Date = today.AddDays(daysAhead), StartTime = slot.StartTime, EndTime = slot.EndTime,
            Price = db.Pricings.Where(p => p.ListingId == badminton.Id && p.Category == customer.Category && !p.IsMemberPrice)
                .OrderByDescending(p => p.EffectiveFrom).Select(p => p.Price).First(),
            BookingType = BookingType.Paid, Status = BookingStatus.Confirmed
        };
        var online = BookingFor(officer, 2);
        var cash = BookingFor(civilian, 1);
        cash.CreatedByAdmin = staff;
        db.Bookings.AddRange(online, cash);
        db.SaveChanges();

        db.Payments.AddRange(
            new Payment { User = officer, ReferenceType = PaymentReferenceType.Membership, ReferenceId = membership.Id,
                Amount = plan.BasePrice, Method = PaymentMethod.Online, Status = PaymentStatus.Completed, GatewayReference = "SIM-DEMO-MEMBERSHIP" },
            new Payment { User = officer, ReferenceType = PaymentReferenceType.Booking, ReferenceId = online.Id,
                Amount = online.Price, Method = PaymentMethod.Online, Status = PaymentStatus.Pending },
            new Payment { User = civilian, ReferenceType = PaymentReferenceType.Booking, ReferenceId = cash.Id,
                Amount = cash.Price, Method = PaymentMethod.Cash, RecordedByAdmin = staff, Status = PaymentStatus.Completed });
        db.SaveChanges();

        string Password(string role)
        {
            var value = configuration[$"Demo:{role}Password"];
            if (value is null || value.Length < 16)
                throw new InvalidOperationException($"Demo:{role}Password must contain at least 16 characters.");
            return value;
        }
    }

    private static AdminAccount CreateAdmin(string name, string email, AdminRole role, string password)
    {
        var account = new AdminAccount { FullName = name, Email = email, Role = role, PasswordHash = string.Empty };
        account.PasswordHash = new PasswordHasher<AdminAccount>().HashPassword(account, password);
        return account;
    }

    private static User CreateCustomer(string name, string email, CustomerCategory category, string password)
    {
        var user = new User { FullName = name, Email = email, Category = category, PhoneNumber = "00000000000", PasswordHash = string.Empty };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        return user;
    }
}
