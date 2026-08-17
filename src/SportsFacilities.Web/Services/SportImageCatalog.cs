namespace SportsFacilities.Web.Services;

// Temporary image sourcing for facility/listing/membership cards on the public pages —
// no facility photography exists yet, so this maps each real Listing/Facility name (already
// pulled from the database, never hardcoded here) to a keyword-relevant placeholder photo.
// A stable `lock` value per entry keeps the same photo showing on every request instead of
// a random one reshuffling on each page load.
//
// To swap in real official photography later: replace Url()'s implementation to build a
// local path (e.g. "/images/sports/{keyword}.jpg") instead of the external URL — every
// call site stays the same, since they all go through this one method.
public static class SportImageCatalog
{
    private static readonly Dictionary<string, (string Keyword, int Lock)> Entries = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Badminton"] = ("badminton", 1),
        ["Basketball"] = ("basketball-court", 2),
        ["Table Tennis"] = ("table-tennis", 3),
        ["Gym"] = ("gym-interior", 4),
        ["Swimming Pool"] = ("swimming-pool", 5),
        ["Volleyball"] = ("volleyball-court", 6),
        ["Padel"] = ("padel-court", 7),
        ["Padel Court"] = ("padel-court", 7),
        ["Tennis"] = ("tennis-court", 8),
        ["Pickleball"] = ("pickleball", 9),
        ["Squash"] = ("squash-court", 10),
        ["Football"] = ("football-field", 11),
        ["Futsal"] = ("futsal-court", 12),
        ["Cricket"] = ("cricket-field", 13),
        ["Cricket Ground"] = ("cricket-field", 13),
        ["18-Hole Golf Course"] = ("golf-course", 14),
        ["Golf Range"] = ("golf-driving-range", 15),
        // Facility/category covers
        ["Gymnasium"] = ("gymnasium-sports", 16),
        ["Squash & Outdoor Sports"] = ("outdoor-sports-complex", 17),
        ["Golf"] = ("golf-course-landscape", 18),
    };

    private const string FallbackKeyword = "sports-facility";

    public static string Url(string name, int width, int height)
    {
        var (keyword, seed) = Entries.TryGetValue(name, out var entry) ? entry : (FallbackKeyword, 0);
        return $"https://loremflickr.com/{width}/{height}/{keyword}?lock={seed}";
    }

    // Same keyword, `count` different stable locks — gives the image gallery/carousel
    // (Views/Shared/Components/_ImageGallery.cshtml) real distinct-but-stable photos to
    // rotate through instead of showing the same single photo three times.
    public static List<string> Urls(string name, int width, int height, int count)
    {
        var (keyword, seed) = Entries.TryGetValue(name, out var entry) ? entry : (FallbackKeyword, 0);
        return Enumerable.Range(0, count)
            .Select(i => $"https://loremflickr.com/{width}/{height}/{keyword}?lock={seed * 100 + i}")
            .ToList();
    }
}
