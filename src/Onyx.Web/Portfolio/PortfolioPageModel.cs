namespace Onyx.Web.Portfolio;

/// <summary>
/// What the portfolio view needs beyond the layout: the CTA target, the WhatsApp switch and the consent states. Title, canonical,
/// hreflang, Open Graph and JSON-LD go through <c>SeoContext</c> and the public layout, like every other page.
/// </summary>
/// <param name="CtaHref">Where the calls to action lead: the WhatsApp conversation, or the site's contact page.</param>
/// <param name="WhatsAppNumber">Digits of the WhatsApp number shown in the contact block; empty when WhatsApp is off.</param>
/// <param name="WhatsAppMessage">Pre-filled WhatsApp message; empty when WhatsApp is off.</param>
/// <param name="ShowWhatsApp">False keeps the WhatsApp marks hidden and the calls to action on the site's own contact page.</param>
/// <param name="SiteHome">Absolute URL of the site root; the page script keeps campaign parameters on links to it.</param>
/// <param name="ConsentAnalytics">The visitor's analytics choice: <c>granted</c>, <c>denied</c> or <c>unknown</c>.</param>
/// <param name="ConsentMarketing">The visitor's marketing choice: <c>granted</c>, <c>denied</c> or <c>unknown</c>.</param>
public sealed record PortfolioPageModel(
    string CtaHref,
    string WhatsAppNumber,
    string WhatsAppMessage,
    bool ShowWhatsApp,
    string SiteHome,
    string ConsentAnalytics,
    string ConsentMarketing)
{
    /// <summary>Display form of the WhatsApp number (+966 50 414 5417), or null when it is not a plausible full number.</summary>
    public string? WhatsAppDisplay => WhatsAppNumber.Length is >= 11 and <= 15
        ? $"+{WhatsAppNumber[..3]} {WhatsAppNumber[3..5]} {WhatsAppNumber[5..8]} {WhatsAppNumber[8..]}"
        : null;

    /// <summary>A WhatsApp conversation opens in a new tab; the site's own contact page opens in place.</summary>
    public string? CtaTarget => ShowWhatsApp ? "_blank" : null;

    /// <summary>Paired with <see cref="CtaTarget"/>.</summary>
    public string? CtaRel => ShowWhatsApp ? "noopener" : null;
}
