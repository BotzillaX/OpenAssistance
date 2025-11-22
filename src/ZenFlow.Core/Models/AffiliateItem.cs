namespace ZenFlow.Core.Models;

public class AffiliateItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string AffiliateLink { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty; // Optional for later
    public string Category { get; set; } = "General"; // e.g., "Tea", "Yoga", "Book"
}