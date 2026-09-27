namespace SportsFacilities.Web.Services;

// Single source of truth for facility/listing artwork, used by every customer-facing card,
// hero, thumbnail and booking row. Call sites go through Url()/Urls(), so a database name is
// never hardcoded in a view and one facility resolves to the SAME picture everywhere it appears —
// facility cards, listing cards, membership amenity thumbnails, My Bookings rows and booking
// confirmations all read this table, so Facilities and Bookings can never drift apart.
//
// All assets are local static files under wwwroot/images/sports/, served by
// app.MapStaticAssets() (Program.cs). That is deliberate:
//   1. No third-party image host. The original implementation pulled
//      https://loremflickr.com/... at render time, so every page load depended on an external
//      service staying up and could show a broken icon (or an unrelated photo) if it didn't.
//   2. It deploys as-is. wwwroot is part of the publish output, and every URL below is a
//      root-relative /images/sports/... path, so no host, port or absolute Windows path is
//      ever baked into the markup — the same string works on localhost and on Railway.
//   3. width/height are advisory only. Raster photos don't scale like the vector fallbacks did,
//      but the requesting CSS box (object-fit: cover) fits/crops whatever the browser is given,
//      so the parameters are kept purely so no call site has to change.
//
// TO ADD A FACILITY PHOTO: drop the file into wwwroot/images/sports/ and add one row to Assets.
// Nothing else in the application needs to change — no schema change, no migration, no view edit.
public static class SportImageCatalog
{
    // Database Facility/Listing name -> file name inside wwwroot/images/sports.
    //
    // This is an exact-match table on purpose. A substring/fuzzy match can silently point
    // "Cricket Ground" at a net photo, which is a worse outcome than a visible fallback, so the
    // only differences tolerated automatically are casing and surrounding whitespace; anything
    // else has to be listed here explicitly. Keep this table in step with the rows added in
    // DbSeeder.SeedFacilitiesAndListings.
    //
    // The photos below are the real photographs copied verbatim out of the photos/ folder at the
    // repository root (the app cannot serve that folder, hence the copy into wwwroot). Every entry
    // points at the CURRENT file in that folder: where a photo was later re-supplied under a new
    // extension (photos/badminton.jpg over badminton.jfif, photos/padel court.jpg over
    // padel court.jfif) the newer file wins and the superseded one is no longer referenced.
    // .jpg/.jfif/.svg are all mapped by ASP.NET Core's content-type provider, so no re-encoding
    // is needed for them. Two sources still are, for extension reasons only:
    //   photos/table tennis.avif -> table tennis.jpg   (source has no dependable browser support)
    //   photos/box cricket       -> box cricket.jpg    (WebP, and the file had NO extension)
    // Both were transcoded to JPEG (quality 90) only; the image content is unchanged.
    private static readonly Dictionary<string, string> Assets = new(StringComparer.OrdinalIgnoreCase)
    {
        // Facility 1 - Gymnasium listings
        ["Badminton"] = "badminton.jpg",              // photos/badminton.jpg
        ["Basketball"] = "basketball.jpg",            // photos/basketball.jpg
        ["Table Tennis"] = "table tennis.jpg",        // photos/table tennis.avif (re-encoded)
        ["Gym"] = "gym.jfif",                         // photos/gym.jfif
        ["Swimming Pool"] = "swimming pool.jfif",     // photos/swimming pool.jfif
        ["Volleyball"] = "volleyball.jfif",          // photos/volleyball.jfif

        // Facility 2 - Squash & Outdoor Sports listings.
        // "Padel Court" is the one customer-facing padel court. The database also carries a
        // "Padel" row for the same physical court, but Facility.UniqueListings now drops it, so
        // no view can offer or link it (see Data/Entities/Facility.cs). The ["Padel"] row below
        // is kept only so a booking that already exists against that hidden row still renders a
        // real padel photo in My Bookings instead of the generic placeholder — no such row is
        // reachable for new bookings.
        ["Padel"] = "padel court.jpg",                // hidden duplicate; kept for legacy bookings
        ["Padel Court"] = "padel court.jpg",          // photos/padel court.jpg
        ["Tennis"] = "tennis.jfif",                   // photos/tennis.jfif
        ["Pickleball"] = "pickle ball.jfif",          // photos/pickle ball.jfif
        ["Squash"] = "squash.jpg",                    // photos/squash.jpg
        ["Football"] = "football.jfif",               // photos/football.jfif
        ["Futsal"] = "futsal.jfif",                   // photos/futsal.jfif
        // The indoor net court is listed to customers as "Box Cricket" and has its own photograph.
        // "Cricket Ground" is the separate outdoor ground and keeps photos/cricket.jfif — the two
        // are different real facilities, so neither borrows the other's picture. The ["Cricket"]
        // row is the pre-rename database name for the same indoor court; Listing.CustomerFacingNames
        // renders it as "Box Cricket", so it is mapped to the same photo rather than left pointing
        // at the ground.
        ["Box Cricket"] = "box cricket.jfif",           // photos/box cricket.jfif
        ["Cricket"] = "box cricket.jfif",               // legacy name for the row above
        ["Cricket Ground"] = "cricket.jfif",           // photos/cricket.jfif

        // Facility 3 - Golf listings
        ["18-Hole Golf Course"] = "18-Hole Golf Course.jfif",  // photos/18-Hole Golf Course.jfif
        ["Golf Range"] = "golf range.jfif",          // photos/golf range.jfif

        // Facility-level covers (the three facility cards, and the membership plan cards).
        // Each of the three now has a facility-wide photograph in the photos/ folder.
        ["Gymnasium"] = "gymnasium.jpg",              // photos/gymnasium.jpg
        ["Squash & Outdoor Sports"] = "squash and outdoor sports.jfif",  // photos/squash and outdoor sports.jfif
        ["Golf"] = "golf.jpg",                       // photos/golf.jpg

        // Name variants that may exist on an already-populated database. They are mapped to the
        // correct sport photo instead of falling through to the generic placeholder, but they
        // are NOT hidden: a variant row is a data question for the facility owner, not
        // something the read layer should silently swallow.
        ["Badminton Court"] = "badminton.jpg",
        ["Basketball Court"] = "basketball.jpg",
        ["Single Padel Court"] = "padel court.jpg",
        ["Padel Courts"] = "padel court.jpg",
        ["Tennis Court"] = "tennis.jfif",
        ["Squash Court"] = "squash.jpg",
        ["Football Ground"] = "football.jfif",
        // Box cricket is indoor net cricket, so it is the right picture for the net/indoor
        // name variants below. Same photograph as the "Box Cricket" listing above.
        ["Cricket Net"] = "box cricket.jfif",          // photos/box cricket.jfif
        ["Cricket Nets"] = "box cricket.jfif",
        ["Indoor Cricket"] = "box cricket.jfif",
    };

    private const string BasePath = "/images/sports/";
    private const string FallbackAsset = "fallback.svg";

    // Last-resort artwork for a name that has no row above. Referenced by the onerror handler
    // on every rendered <img> as well, so a file that is deleted or fails to publish still
    // resolves to a real image rather than a broken-image icon.
    public static string FallbackUrl => BasePath + FallbackAsset;

    // width/height are kept for call-site compatibility and are intentionally unused: the
    // assets are either vector or photos sized for the card boxes, so the browser scales them
    // to whatever box CSS gives them.
    public static string Url(string? name, int width, int height)
    {
        _ = width;
        _ = height;
        // The supplied photo file names contain spaces ("padel court.jpg"), which is legal in
        // a request path but not in a well-formed URL. Escaping here keeps every generated
        // src a valid absolute URL; ASP.NET Core matches it against the decoded route.
        return BasePath + Uri.EscapeDataString(Asset(name));
    }

    // The gallery partial (Views/Shared/Components/_ImageGallery.cshtml) documents that it
    // renders a plain single image with no carousel controls when given one URL, which is what
    // a single photo per sport produces. `count` is accepted so the two call sites that ask
    // for three photos keep compiling; repeat the same asset rather than inventing filler.
    public static List<string> Urls(string? name, int width, int height, int count)
    {
        _ = count;
        return [Url(name, width, height)];
    }

    private static string Asset(string? name) =>
        !string.IsNullOrWhiteSpace(name) && Assets.TryGetValue(name.Trim(), out var asset) ? asset : FallbackAsset;
}
