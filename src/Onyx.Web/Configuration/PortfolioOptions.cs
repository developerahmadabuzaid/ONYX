using System.ComponentModel.DataAnnotations;

namespace Onyx.Web.Configuration;

/// <summary>
/// Bound from <c>Portfolio</c>: the creative portfolio landing page (ad campaigns: TikTok / Instagram / Facebook).
/// White-route channels are forbidden in launch copy (CLAUDE.md §1), so <see cref="ShowWhatsApp"/> is off by default and the
/// page's calls to action instead lead to the site's own contact page. Turning it on is an owner decision.
/// </summary>
public sealed class PortfolioOptions
{
    public const string SectionName = "Portfolio";

    /// <summary>When false, WhatsApp contact affordances are hidden and every CTA links to the site's contact page.</summary>
    public bool ShowWhatsApp { get; set; }

    /// <summary>International format, digits only (no <c>+</c>, no spaces). Used only when <see cref="ShowWhatsApp"/> is true.</summary>
    [RegularExpression("^[0-9]{8,15}$")]
    public string? WhatsAppNumber { get; set; }

    /// <summary>Pre-filled WhatsApp message. Used only when <see cref="ShowWhatsApp"/> is true.</summary>
    [StringLength(500)]
    public string? WhatsAppMessage { get; set; }
}
