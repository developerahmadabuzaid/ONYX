using Onyx.Web.Localization;

namespace Onyx.Web.Portfolio;

/// <summary>
/// The creative portfolio landing page used by the paid social campaigns. It is authored in Arabic only, so the route exists in
/// Arabic (<c>/ar/الأعمال-الإبداعية</c>) and no English alternative is registered: an English URL with Arabic content would be a
/// doorway page (CLAUDE.md §2.5). <c>/portfolio</c> answers 301 with the same target for links that are already in the wild.
/// </summary>
public static class PortfolioPages
{
    public const string Portfolio = "portfolio";

    /// <summary>Localized first segment of the page (Arabic only).</summary>
    public static IReadOnlyDictionary<string, string> Segments { get; } =
        new Dictionary<string, string>(StringComparer.Ordinal) { ["ar"] = "الأعمال-الإبداعية" };

    /// <summary>Path of the page without the language prefix, used by the campaign link <c>/portfolio</c>.</summary>
    public const string CampaignPath = "/portfolio";

    public static LocalizedRoute Route => new(Portfolio, "Portfolio", "Index", Segments);
}
