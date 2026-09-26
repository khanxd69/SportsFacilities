namespace SportsFacilities.Web.Services;

// Single source of truth for facility/listing artwork, used by every customer-facing card,
// hero and thumbnail (all call sites go through Url()/Urls(), so the DB name is never
// hardcoded in a view).
//
// Images are local static assets in wwwroot/images/sports/ — one deterministic, hand-drawn
// vector per sport, in the app's navy/gold palette. That matters for three reasons:
//   1. No third-party image host. The previous implementation pulled
//      https://loremflickr.com/... at render time, so every page load depended on an external
//      service staying up and could show a broken icon (or an unrelated photo) if it didn't.
//   2. One asset serves every size the UI asks for. Cards request 640x480, the facility hero
//      1600x500, membership thumbnails 200x150; SVG scales, so the old per-size parameters
//      are now advisory and kept only so no call site has to change.
//   3. A name always maps to ITS OWN asset. The old keyword+lock table pointed "Padel" and
//      "Padel Court" (and "Cricket"/"Cricket Ground") at the identical URL, which is what
//      made two legitimately different listings look like one court duplicated on screen.
//
// Unknown names still resolve to fallback.svg rather than a broken image, and every call site
// additionally has an onerror handler pointing at the same file. To drop in real photography
// later, replace the .svg assets in that folder with same-named .jpg files and change the
// extension constant below — nothing else moves.
public static class SportImageCatalog
{
    // Listing / Facility name (from the database) -> asset file name in wwwroot/images/sports.
    // Names not listed here fall back to fallback.svg; keep this table in step with new rows
    // added in DbSeeder.SeedFacilitiesAndListings.
    private static readonly Dictionary<string, string> Assets = new(StringComparer.OrdinalIgnoreCase)
    {
        // Facility 1 — Gymnasium listings
        ["Badminton"] = "badminton",
        ["Basketball"] = "basketball",
        ["Table Tennis"] = "table-tennis",
        ["Gym"] = "gym",
        ["Swimming Pool"] = "swimming-pool",
        ["Volleyball"] = "volleyball",

        // Facility 2 — Squash & Outdoor Sports listings.
        // "Padel" and "Padel Court" are two separate listings in the spec
        // (Dev-Docs/Pasted markdown.md §4/§5) and get separate, visually different artwork so
        // the pair never reads as one court shown twice.
        ["Padel"] = "padel",
        ["Padel Court"] = "padel-court",
        ["Tennis"] = "tennis",
        ["Pickleball"] = "pickleball",
        ["Squash"] = "squash",
        ["Football"] = "football",
        ["Futsal"] = "futsal",
        ["Cricket"] = "cricket",
        ["Cricket Ground"] = "cricket-ground",

        // Facility 3 — Golf listings
        ["18-Hole Golf Course"] = "golf",
        ["Golf Range"] = "golf-range",

        // Facility-level covers (facility cards, membership plan cards)
        ["Gymnasium"] = "gymnasium",
        ["Squash & Outdoor Sports"] = "outdoor-sports",
        ["Golf"] = "golf",

        // Name variants that may exist on an already-populated database. They are mapped to
        // the correct sport artwork instead of falling through to the generic placeholder, but
        // they are NOT hidden: a variant row is a data question for the facility owner, not
        // something the read layer should silently swallow.
        ["Badminton Court"] = "badminton",
        ["Basketball Court"] = "basketball",
        ["Single Padel Court"] = "padel-court",
        ["Padel Courts"] = "padel",
        ["Tennis Court"] = "tennis",
        ["Squash Court"] = "squash",
        ["Football Ground"] = "football",
        ["Cricket Net"] = "cricket-net",
        ["Cricket Nets"] = "cricket-net",
        ["Indoor Cricket"] = "cricket-net",
    };

    private const string Extension = ".svg";
    private const string FallbackAsset = "fallback";
    private const string BasePath = "/images/sports/";

    // width/height are kept for call-site compatibility and are intentionally unused: the
    // assets are vector, so the browser scales them to whatever box CSS gives them.
    public static string Url(string name, int width, int height) => BasePath + Asset(name) + Extension;

    // The gallery partial (Views/Shared/Components/_ImageGallery.cshtml) documents that it
    // renders a plain single image with no carousel controls when given one URL, which is what
    // a single artwork per sport produces. `count` is accepted so the two call sites that ask
    // for three photos keep compiling; repeat the same asset rather than inventing filler.
    public static List<string> Urls(string name, int width, int height, int count)
    {
        _ = count;
        return [Url(name, width, height)];
    }

    private static string Asset(string name) =>
        !string.IsNullOrWhiteSpace(name) && Assets.TryGetValue(name.Trim(), out var asset) ? asset : FallbackAsset;
}
