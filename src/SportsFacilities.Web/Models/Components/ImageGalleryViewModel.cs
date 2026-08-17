namespace SportsFacilities.Web.Models.Components;

// Contract for the shared _ImageGallery partial — a glass-framed image carousel (prev/next
// controls, dot indicators) that replaces a single static <img> wherever a facility/listing
// has more than one photo (SportImageCatalog.Urls). Falls back to a plain single image with
// no controls when only one URL is supplied, so callers never need to branch on count.
public class ImageGalleryViewModel
{
    public required string Id { get; init; }
    public required IReadOnlyList<string> ImageUrls { get; init; }
    public required string Alt { get; init; }
}
