using Microsoft.AspNetCore.Identity;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data.Entities;
using SportsFacilities.Web.Services;

namespace SportsFacilities.Web.Data;

// Dev-only bootstrap: Head of Sports accounts are never created through public signup
// (§6D, §32), so without this there would be no way to log in as one locally. Logs the
// generated password to the console the same way MockEmailSender does — there is no admin
// UI to create the first Head of Sports account yet (Chief/Staff creation is Phase 12-13).
public static class DbSeeder
{
    public static void SeedDefaultHeadOfSports(ApplicationDbContext db, ILogger logger)
    {
        if (db.AdminAccounts.Any())
        {
            return;
        }

        var password = CredentialGenerator.GeneratePassword();
        var hasher = new PasswordHasher<AdminAccount>();

        var head = new AdminAccount
        {
            FullName = "Default Head of Sports",
            Email = "head@example.com",
            Role = AdminRole.HeadOfSports,
            PasswordHash = string.Empty,
            MustChangePassword = true
        };
        head.PasswordHash = hasher.HashPassword(head, password);

        db.AdminAccounts.Add(head);
        db.SaveChanges();

        logger.LogWarning(
            "[DEV SEED] Created default Head of Sports account — Email: {Email} | Password: {Password}",
            head.Email, password);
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
                new Listing { Name = "Cricket" },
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
    // real prices need to come from the organization once Chief/Head of Sports pricing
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

        var categories = new[] { CustomerCategory.BachelorStudent, CustomerCategory.MasterStudent, CustomerCategory.Outsider };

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
    // exist anywhere in Dev-Docs. Golf eligibility restricted to Master Student is the [REC]
    // interpretation of the open item in checkpoint §10.1 (only hint given: §8 "Master
    // students being the current intended eligible category"). Gymnasium is open to all
    // three categories — nothing in the spec restricts who may buy it.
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
                RestrictedToCategory = CustomerCategory.MasterStudent
            });

        db.SaveChanges();
    }
}
