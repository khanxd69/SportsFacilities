using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Data.Entities;

namespace SportsFacilities.Web.Services;

// Booking creation/cancellation rules from Dev-Docs §14 (capacity), §17 (concurrent-booking
// protection), §18 (24h cancellation cutoff). No real Membership entity exists yet (Phase
// 8/9), so IsMemberPrice/MemberAccess bookings are unreachable for now — every booking here
// is Paid, non-member pricing.
public class BookingService(ApplicationDbContext db)
{
    public async Task<List<SlotOption>> GetSlotOptionsAsync(int listingId, DateOnly date, CustomerCategory category)
    {
        var listing = await db.Listings.FindAsync(listingId)
            ?? throw new InvalidOperationException($"Listing {listingId} not found.");

        var price = await db.Pricings
            .Where(p => p.ListingId == listingId && p.Category == category && !p.IsMemberPrice)
            .OrderByDescending(p => p.EffectiveFrom)
            .Select(p => (decimal?)p.Price)
            .FirstOrDefaultAsync();

        var bookedCounts = await db.Bookings
            .Where(b => b.ListingId == listingId && b.Date == date && b.Status != BookingStatus.Cancelled)
            .GroupBy(b => b.StartTime)
            .Select(g => new { StartTime = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.StartTime, g => g.Count);

        var now = DateTime.Now;
        var slots = await GetActiveTimeSlotsAsync(listingId);

        return slots.Select(slot =>
        {
            var slotStart = date.ToDateTime(slot.StartTime);
            var bookedCount = bookedCounts.GetValueOrDefault(slot.StartTime);
            int? remaining = listing.Capacity is int capacity ? Math.Max(0, capacity - bookedCount) : null;

            return new SlotOption
            {
                Start = slot.StartTime,
                End = slot.EndTime,
                Price = price,
                RemainingCapacity = remaining,
                IsPast = slotStart <= now
            };
        }).ToList();
    }

    // Chief-editable per listing (ChiefController.EditListing) — see ListingTimeSlot. Falls
    // back to the old fixed 4-slot schedule if a listing somehow has no rows (shouldn't
    // happen post-seed, but keeps a freshly-added listing bookable before anyone sets slots).
    private async Task<List<ListingTimeSlot>> GetActiveTimeSlotsAsync(int listingId)
    {
        var slots = await db.ListingTimeSlots
            .Where(t => t.ListingId == listingId)
            .OrderBy(t => t.StartTime)
            .ToListAsync();

        return slots.Count > 0
            ? slots.Where(t => t.IsActive).ToList()
            : BookingSlots.Daily.Select(s => new ListingTimeSlot { ListingId = listingId, StartTime = s.Start, EndTime = s.End }).ToList();
    }

    // createdByAdminId/recordCashPayment: used by Staff creating an offline booking on a
    // customer's behalf (§19/§20) — records who made it and a Cash Payment row. Null for a
    // customer's own self-service booking, which still has no Payment row (no gateway yet).
    public async Task<BookingResult> CreateBookingAsync(
        int userId, int listingId, DateOnly date, TimeOnly start, TimeOnly end,
        int? createdByAdminId = null, bool recordCashPayment = false)
    {
        if (date.ToDateTime(start) <= DateTime.Now)
        {
            return new BookingResult(false, "That slot is in the past.", null);
        }
        if (date > DateOnly.FromDateTime(DateTime.Today.AddDays(BookingSlots.MaxDaysAhead)))
        {
            return new BookingResult(false, "That date is too far in advance to book.", null);
        }

        var user = await db.Users.FindAsync(userId)
            ?? throw new InvalidOperationException($"User {userId} not found.");

        await using var transaction = await db.Database.BeginTransactionAsync();

        // Row-locks the listing for the duration of the transaction so two concurrent
        // requests for the last available spot can't both pass the capacity check —
        // the second waits for the first to commit, then re-reads the up-to-date count
        // (Dev-Docs §17: first successfully completed transaction wins).
        var listing = await db.Listings
            .FromSqlInterpolated($"SELECT * FROM \"Listings\" WHERE \"Id\" = {listingId} FOR UPDATE")
            .AsNoTracking()
            .FirstOrDefaultAsync();
        if (listing is null || !listing.IsActive || Facility.IsSupersededAlias(listing.Name))
        {
            return new BookingResult(false, "Listing not found.", null);
        }

        // Authoritative check, not just the display-layer filtering BookingsController.Create
        // and Facilities/Details already do — this is the one place every booking path
        // (customer self-service, Staff offline) actually goes through, so an inactive
        // facility has to be enforced here to really mean "not bookable."
        var facilityIsActive = await db.Facilities
            .Where(f => f.Id == listing.FacilityId)
            .Select(f => f.IsActive && f.CoveredByMembership == MembershipType.Gymnasium)
            .FirstOrDefaultAsync();
        if (!facilityIsActive)
        {
            return new BookingResult(false, "This facility isn't currently accepting bookings.", null);
        }

        var availableSlots = await GetActiveTimeSlotsAsync(listingId);
        if (!availableSlots.Any(slot => slot.StartTime == start && slot.EndTime == end))
        {
            return new BookingResult(false, "That time slot is no longer available. Please choose another.", null);
        }

        var price = await db.Pricings
            .Where(p => p.ListingId == listingId && p.Category == user.Category && !p.IsMemberPrice)
            .OrderByDescending(p => p.EffectiveFrom)
            .Select(p => (decimal?)p.Price)
            .FirstOrDefaultAsync();
        if (price is null)
        {
            return new BookingResult(false, "This listing isn't available for booking yet.", null);
        }

        if (listing.Capacity is int capacity)
        {
            var bookedCount = await db.Bookings
                .CountAsync(b => b.ListingId == listingId && b.Date == date && b.StartTime == start
                    && b.Status != BookingStatus.Cancelled);
            if (bookedCount >= capacity)
            {
                return new BookingResult(false, "That slot is full. Please pick another time.", null);
            }
        }

        var booking = new Booking
        {
            UserId = userId,
            ListingId = listingId,
            Date = date,
            StartTime = start,
            EndTime = end,
            UserCategory = user.Category,
            BookingType = BookingType.Paid,
            Price = price.Value,
            Status = BookingStatus.Confirmed,
            CreatedById = createdByAdminId
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();

        Payment? payment = null;
        if (recordCashPayment && createdByAdminId is not null)
        {
            payment = new Payment
            {
                UserId = userId,
                ReferenceType = PaymentReferenceType.Booking,
                ReferenceId = booking.Id,
                Amount = price.Value,
                Method = PaymentMethod.Cash,
                Status = PaymentStatus.Completed,
                RecordedByAdminId = createdByAdminId
            };
            db.Payments.Add(payment);
            await db.SaveChangesAsync();
        }
        else if (createdByAdminId is null)
        {
            // Self-service booking: pay Online. The booking itself is confirmed immediately
            // (slot is reserved either way, same as a Cash booking) — the Payment starts
            // Pending and the customer completes it via PaymentsController right after.
            // SIMULATED GATEWAY — see Services/PaymentGatewayService.cs for the v2/MVP
            // integration point; nothing here talks to a real payment provider.
            payment = new Payment
            {
                UserId = userId,
                ReferenceType = PaymentReferenceType.Booking,
                ReferenceId = booking.Id,
                Amount = price.Value,
                Method = PaymentMethod.Online,
                Status = PaymentStatus.Pending
            };
            db.Payments.Add(payment);
            await db.SaveChangesAsync();
        }

        await transaction.CommitAsync();

        return new BookingResult(true, null, booking, payment);
    }

    public async Task<BookingResult> CancelBookingAsync(int bookingId, int userId)
    {
        var booking = await db.Bookings.FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId);
        if (booking is null)
        {
            return new BookingResult(false, "Booking not found.", null);
        }
        if (booking.Status != BookingStatus.Confirmed)
        {
            return new BookingResult(false, "This booking can't be cancelled.", booking);
        }

        var startsAt = booking.Date.ToDateTime(booking.StartTime);
        if (startsAt <= DateTime.Now.AddHours(BookingSlots.CancellationCutoffHours))
        {
            return new BookingResult(false,
                $"Bookings can only be cancelled at least {BookingSlots.CancellationCutoffHours} hours in advance.", booking);
        }

        booking.Status = BookingStatus.Cancelled;
        await db.SaveChangesAsync();
        return new BookingResult(true, null, booking);
    }
}
