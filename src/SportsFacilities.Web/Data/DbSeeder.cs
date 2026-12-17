using Microsoft.AspNetCore.Identity;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Data;

// Dev-only bootstrap: S/O Sports accounts are never created through public signup
// (§6D, §32), so without this there would be no way to log in as one locally. Logs the
// generated password to the console the same way MockEmailSender does — there is no admin
// UI to create the first S/O Sports account yet (Chief/Staff creation is Phase 12-13).
public static class DbSeeder
{
    public static void SeedBootstrapAdmin(ApplicationDbContext db, IConfiguration configuration)
    {
        if (db.AdminAccounts.Any(a => a.Role == AdminRole.SoSports))
            return;

        var email = configuration["BootstrapAdmin:Email"]?.Trim();
        var password = configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrEmpty(email) && string.IsNullOrEmpty(password))
            return;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password) || password.Length < 16)
            throw new InvalidOperationException("First admin setup requires an email and a password of at least 16 characters.");

        var admin = new AdminAccount
        {
            FullName = "S/O Sports",
            Email = email,
            Role = AdminRole.SoSports,
            PasswordHash = string.Empty,
            MustChangePassword = true
        };
        admin.PasswordHash = new PasswordHasher<AdminAccount>().HashPassword(admin, password);
        db.AdminAccounts.Add(admin);
        db.SaveChanges();
    }

    public static void SeedDefaultSoSports(ApplicationDbContext db, ILogger logger)
    {
        var hasher = new PasswordHasher<AdminAccount>();

        var demoAccounts = new (string FullName, string Email, string Password, AdminRole Role)[]
        {
            ("Default S/O Sports", "sosports@example.com", "SoSports@123", AdminRole.SoSports),
            ("Default Chief", "chief@example.com", "Chief@123", AdminRole.Chief),
            ("Default Staff", "staff@example.com", "Staff@123", AdminRole.Staff)
        };

        var changed = false;

        foreach (var (fullName, email, password, role) in demoAccounts)
        {
            var existing = db.AdminAccounts.FirstOrDefault(a => a.Email == email);
            if (existing is not null)
            {
                // Update password hash if the account already exists (e.g. from a previous
                // seed with a random password) so the fixed dev credentials always work.
                var verification = hasher.VerifyHashedPassword(existing, existing.PasswordHash, password);
                if (verification == PasswordVerificationResult.Failed)
                {
                    existing.PasswordHash = hasher.HashPassword(existing, password);
                    existing.MustChangePassword = false;
                    changed = true;
                }
                continue;
            }

            var admin = new AdminAccount
            {
                FullName = fullName,
                Email = email,
                Role = role,
                PasswordHash = string.Empty,
                MustChangePassword = false
            };
            admin.PasswordHash = hasher.HashPassword(admin, password);
            db.AdminAccounts.Add(admin);
            changed = true;

            logger.LogWarning(
                "[DEV SEED] Created default {Role} account — Email: {Email} | Password: {Password}",
                role, email, password);
        }

        if (changed)
        {
            db.SaveChanges();
        }
    }

    // Wires up Staff→Chief relationship and assigns the Chief to the first facility so the
    // demo accounts have real data to work with when they log in. Idempotent — only runs
    // when the relationships aren't already set.
    public static void SeedDemoRelationships(ApplicationDbContext db)
    {
        var chief = db.AdminAccounts.FirstOrDefault(a => a.Role == AdminRole.Chief);
        var staff = db.AdminAccounts.FirstOrDefault(a => a.Role == AdminRole.Staff);
        if (chief is null || staff is null)
        {
            return;
        }

        var changed = false;

        // Link Staff → Chief
        if (staff.ChiefAdminId is null)
        {
            staff.ChiefAdminId = chief.Id;
            changed = true;
        }

        // Assign Chief to the first facility (Gymnasium)
        var gymnasium = db.Facilities.FirstOrDefault(f => f.Name == "Gymnasium");
        if (gymnasium is not null && gymnasium.ChiefAccountId is null)
        {
            gymnasium.ChiefAccountId = chief.Id;
            changed = true;
        }

        // Assign Chief to Squash & Outdoor Sports too (both covered by Gymnasium Membership)
        var squashOutdoor = db.Facilities.FirstOrDefault(f => f.Name == "Squash & Outdoor Sports");
        if (squashOutdoor is not null && squashOutdoor.ChiefAccountId is null)
        {
            squashOutdoor.ChiefAccountId = chief.Id;
            changed = true;
        }

        // Give Staff a couple of listing permissions under the Chief's facilities
        if (!db.StaffListingPermissions.Any(p => p.StaffAdminId == staff.Id))
        {
            var listingsToAssign = db.Listings
                .Where(l => l.Facility!.ChiefAccountId == chief.Id && (l.Name == "Badminton" || l.Name == "Basketball"))
                .Select(l => l.Id)
                .ToList();
            foreach (var listingId in listingsToAssign)
            {
                db.StaffListingPermissions.Add(new StaffListingPermission
                {
                    StaffAdminId = staff.Id,
                    ListingId = listingId,
                    IsActive = true
                });
            }
            changed = true;
        }

        if (changed)
        {
            db.SaveChanges();
        }
    }

    // Not dev-only mock data — the 3 facilities and their listings are fixed, non-negotiable
    // business rules (Dev-Docs §4, §54.1), so this is genuine baseline content, not a
    // stand-in for something a later phase replaces. Phase 13 (Head of Sports listing
    // management) edits these through a real UI on top of this same data.
    public static void SeedFacilitiesAndListings(ApplicationDbContext db)
    {
        if (db.Facilities.Any())
        {
            return;
        }

        var gymnasium = new Facility
        {
            Name = "Gymnasium",
            Description = "Indoor sports and fitness, covered by Gymnasium Membership.",
            CoveredByMembership = MembershipType.Gymnasium,
            Listings =
            [
                new Listing { Name = "Badminton" },
                new Listing { Name = "Basketball" },
                new Listing { Name = "Table Tennis" },
                new Listing { Name = "Gym", Capacity = 30 },
                new Listing { Name = "Swimming Pool" },
                new Listing { Name = "Volleyball" }
            ]
        };

        var squashOutdoor = new Facility
        {
            Name = "Squash & Outdoor Sports",
            Description = "Outdoor and court sports, also covered by Gymnasium Membership.",
            CoveredByMembership = MembershipType.Gymnasium,
            Listings =
            [
                new Listing { Name = "Padel" },
                new Listing { Name = "Padel Court" },
                new Listing { Name = "Tennis" },
                new Listing { Name = "Pickleball" },
                new Listing { Name = "Squash" },
                new Listing { Name = "Football" },
                new Listing { Name = "Futsal" },
                // "Cricket" is seeded under its real name only in databases created before the
                // rename; Listing.CustomerFacingNames shows it as "Box Cricket" there too, so
                // both old and new databases present the same customer-facing name.
                new Listing { Name = "Box Cricket" },
                new Listing { Name = "Cricket Ground" }
            ]
        };

        var golf = new Facility
        {
            Name = "Golf",
            Description = "Course information and Golf Membership details.",
            CoveredByMembership = MembershipType.Golf,
            Listings =
            [
                new Listing { Name = "18-Hole Golf Course" },
                new Listing { Name = "Golf Range" }
            ]
        };

        db.Facilities.AddRange(gymnasium, squashOutdoor, golf);
        db.SaveChanges();
    }

    // Seeds every listing with the old fixed 4-slot schedule (Constants/BookingSlots.Daily)
    // as real ListingTimeSlot rows, so behavior is unchanged until a Chief actually edits a
    // listing's slots (ChiefController.AddTimeSlot/ToggleTimeSlot).
    public static void SeedDefaultTimeSlots(ApplicationDbContext db)
    {
        if (db.ListingTimeSlots.Any())
        {
            return;
        }

        var listingIds = db.Listings.Select(l => l.Id).ToList();
        var slots = listingIds
            .SelectMany(listingId => BookingSlots.Daily.Select(s => new ListingTimeSlot
            {
                ListingId = listingId,
                StartTime = s.Start,
                EndTime = s.End
            }))
            .ToList();

        db.ListingTimeSlots.AddRange(slots);
        db.SaveChanges();
    }

    // PLACEHOLDER pricing — no price figures exist anywhere in Dev-Docs (§46's "Rs. 500" is
    // an illustrative example about historical price-locking, not a real listing price).
    // A flat PKR 500 per category is seeded purely so the booking flow is testable end-to-end;
    // real prices need to come from the organization once Chief/S/O Sports pricing
    // management exists (Phase 12-13). Golf is excluded — the prototype does not implement
    // Golf booking (§40/§41), so Golf listings are never priced or bookable.
    public static void SeedPlaceholderPricing(ApplicationDbContext db)
    {
        if (db.Pricings.Any())
        {
            return;
        }

        var bookableListingIds = db.Listings
            .Where(l => l.Facility!.CoveredByMembership == MembershipType.Gymnasium)
            .Select(l => l.Id)
            .ToList();

        var categories = new[] { CustomerCategory.CpoSailor, CustomerCategory.Officer, CustomerCategory.Civilian };

        var pricings = bookableListingIds
            .SelectMany(listingId => categories.Select(category => new Pricing
            {
                ListingId = listingId,
                Category = category,
                IsMemberPrice = false,
                Price = 500.00m
            }))
            .ToList();

        db.Pricings.AddRange(pricings);
        db.SaveChanges();
    }

    // PLACEHOLDER pricing again — same gap as booking pricing, no membership fee figures
    // exist anywhere in Dev-Docs. Golf eligibility restricted to Officer (CustomerCategory,
    // was "Master Student") is the [REC] interpretation of the open item in checkpoint §10.1
    // (only hint given: §8 "Master students being the current intended eligible category").
    // Gymnasium is open to all three categories — nothing in the spec restricts who may buy it.
    public static void SeedMembershipPlans(ApplicationDbContext db)
    {
        if (db.MembershipPlans.Any())
        {
            return;
        }

        db.MembershipPlans.AddRange(
            new MembershipPlan
            {
                Type = MembershipType.Gymnasium,
                Name = "Gymnasium Membership",
                Description = "Covers the Gymnasium and Squash & Outdoor Sports facilities.",
                DurationMonths = 12,
                BasePrice = 5000.00m,
                RestrictedToCategory = null
            },
            new MembershipPlan
            {
                Type = MembershipType.Golf,
                Name = "Golf Membership",
                Description = "Covers the 18-Hole Golf Course and Golf Range.",
                DurationMonths = 12,
                BasePrice = 8000.00m,
                RestrictedToCategory = CustomerCategory.Officer
            });

        db.SaveChanges();
    }
}
