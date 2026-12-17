using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Services;

var connection = Environment.GetEnvironmentVariable("SPORTS_TEST_DB")
    ?? throw new InvalidOperationException("Run scripts/check-bookings.sh to create an isolated test database.");
var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseNpgsql(connection).Options;
await using var db = new ApplicationDbContext(options);
await db.Database.MigrateAsync();
DbSeeder.SeedFacilitiesAndListings(db);
DbSeeder.SeedMembershipPlans(db);
DbSeeder.SeedDefaultTimeSlots(db);
DbSeeder.SeedPlaceholderPricing(db);
var passwords = new[] { "Chief", "Staff", "Customer" }.ToDictionary(
    role => $"Demo:{role}Password", _ => (string?)Guid.NewGuid().ToString("N"));
var configuration = new ConfigurationBuilder().AddInMemoryCollection(passwords).Build();
DemoDataSeeder.Seed(db, configuration);
DemoDataSeeder.Seed(db, configuration);
Check(db.Bookings.Count() == 2 && db.Payments.Count() == 3 && db.FamilyMembers.Count() == 1,
    "Seeding twice preserves the original records");

var user = await db.Users.FirstAsync(u => u.Category == CustomerCategory.Civilian);
var staff = await db.AdminAccounts.FirstAsync(a => a.Role == AdminRole.Staff);
var listing = await db.Listings.SingleAsync(l => l.Name == "Badminton");
listing.Capacity = 1;
var date = DateOnly.FromDateTime(DateTime.Today).AddDays(4);
var slots = await db.ListingTimeSlots.Where(s => s.ListingId == listing.Id).OrderBy(s => s.StartTime).ToListAsync();
foreach (var slot in slots)
    slot.IsActive = false;
await db.SaveChangesAsync();
var service = new BookingService(db);
var choices = await service.GetSlotOptionsAsync(listing.Id, date, user.Category);
Check(choices.Count == 0, "Closing every slot closes the schedule");
var first = slots[0];
var offline = await service.CreateBookingAsync(user.Id, listing.Id, date, first.StartTime, first.EndTime, staff.Id, true);
Check(!offline.Success, "Staff cannot reserve a closed slot");
var online = await service.CreateBookingAsync(user.Id, listing.Id, date, first.StartTime, first.EndTime);
Check(!online.Success, "Customers cannot reserve a closed slot");
first.IsActive = true;
await db.SaveChangesAsync();
var changed = await service.CreateBookingAsync(user.Id, listing.Id, date, first.StartTime, first.EndTime.AddMinutes(15));
Check(!changed.Success, "Both endpoints of a reservation match the published slot");
var officer = await db.Users.SingleAsync(u => u.Category == CustomerCategory.Officer);
async Task<BookingResult> Reserve(int userId)
{
    await using var competitor = new ApplicationDbContext(options);
    return await new BookingService(competitor).CreateBookingAsync(userId, listing.Id, date, first.StartTime, first.EndTime);
}
var reservations = await Task.WhenAll(Reserve(user.Id), Reserve(officer.Id));
Check(reservations.Count(r => r.Success) == 1 && db.Bookings.Count() == 3 && db.Payments.Count() == 4,
    "The last place produces exactly one booking and one payment");
choices = await service.GetSlotOptionsAsync(listing.Id, date, user.Category);
Check(choices.Count == 1 && !choices[0].IsBookable && choices[0].RemainingCapacity == 0,
    "The full slot is unavailable to the next customer");

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
    Console.WriteLine($"PASS  {message}");
}
