using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Onyx.Web.Configuration;
using Onyx.Web.Consent;
using Onyx.Web.Content;
using Onyx.Web.Content.SiteContent;
using Onyx.Web.Leads;
using Onyx.Web.Localization;
using Onyx.Web.Portfolio;
using Onyx.Web.Resources;
using Onyx.Web.Security;

namespace Onyx.Web.Controllers;

/// <summary>
/// The creative portfolio page (<c>/ar/الأعمال-الإبداعية</c>, and <c>/portfolio</c> for the campaign links that point at it).
/// It renders standalone (no site header, menu, footer or chat launcher) like the portfolio PDF, keeping the consent banner
/// and analytics tag, with its own scoped styles and script under <c>wwwroot/onyx-portfolio/</c>. SEO goes through
/// <see cref="SeoContext"/> like every other page.
/// The video previews come from Google Drive, and the page markup carries style attributes, hence the two CSP allowances.
/// Nothing here is editable through the CMS: it is a landing page owned by the marketing team as code.
/// </summary>
[AllowsInlineStyles]
[AllowsFrames(PortfolioController.DriveOrigin)]
public sealed class PortfolioController(
    LocalizedRouteTable routes,
    LanguageCatalog languages,
    ConsentState consent,
    SeoContext seo,
    IStringLocalizer<SharedResource> localizer,
    IOptions<SiteOptions> site,
    IOptions<PortfolioOptions> portfolio,
    SiteCopy copy) : Controller
{
    public const string DriveOrigin = "https://drive.google.com";

    /// <summary>Root-relative path of the social share image.</summary>
    public const string ShareImagePath = "/onyx-portfolio/img/og-portfolio.jpg";

    /// <summary>The services the page shows, listed in its structured data (nothing beyond what the page itself presents).</summary>
    private static readonly string[] OfferingKeys =
    [
        "Portfolio.Offering.Video", "Portfolio.Offering.Ideas", "Portfolio.Offering.Talent", "Portfolio.Offering.Identity",
        "Portfolio.Offering.Profiles", "Portfolio.Offering.AiVideo",
    ];

    /// <summary>The short campaign URL used in the ad creatives answers 301 with the localized Arabic page.</summary>
    [HttpGet("/portfolio")]
    public IActionResult Campaign() =>
        routes.PathFor(PortfolioPages.Portfolio, languages.DefaultLanguage) is { } path ? LocalRedirectPermanent(path) : NotFound();

    [HttpGet]
    public IActionResult Index(string lang, string? slug)
    {
        if (!string.IsNullOrEmpty(slug))
        {
            return NotFound();
        }

        // One URL per page: a trailing slash answers 301 instead of serving a duplicate.
        if (Request.Path.Value is { Length: > 1 } requested && requested.EndsWith('/'))
        {
            return LocalRedirectPermanent(SitePaths.Encode(requested.TrimEnd('/')) + Request.QueryString);
        }

        var path = routes.PathFor(PortfolioPages.Portfolio, lang) ?? throw new InvalidOperationException("The portfolio route is not registered.");

        // Only the Arabic page exists, so it is its own x-default and the language switcher offers the English homepage.
        seo.Title = localizer["Portfolio.Seo.Title"].Value;
        seo.Description = localizer["Portfolio.Seo.Description"].Value;
        seo.OpenGraphTitle = localizer["Portfolio.Seo.OgTitle"].Value;
        seo.OpenGraphDescription = seo.Description;
        seo.OpenGraphImagePath = ShareImagePath;
        seo.OpenGraphImageAlt = localizer["Portfolio.Seo.OgImageAlt"].Value;
        seo.CanonicalPath = path;
        seo.Alternates[lang] = path;
        seo.StructuredDataJson = StructuredDataBuilder.BuildSitePage(
            lang,
            site.Value.PublicBaseUrl,
            localizer["Site.Name"].Value,
            "service",
            localizer["Public.Nav.Portfolio"].Value,
            seo.Description,
            path,
            [(localizer["Public.Nav.Home"].Value, $"/{lang}/"), (localizer["Public.Nav.Portfolio"].Value, path)],
            OfferingKeys.Select(key => localizer[key].Value).ToList());

        // Admin → Website settings controls the WhatsApp button; the code-owned Portfolio options apply only when an editor
        // has never saved that section.
        var options = portfolio.Value;
        var configured = copy.Settings?.PortfolioWhatsApp;
        var enabled = configured?.Enabled ?? options.ShowWhatsApp;
        var number = configured?.Number?.Trim() is { Length: > 0 } configuredNumber ? configuredNumber : options.WhatsAppNumber ?? string.Empty;
        var message = SiteCopy.Localized(configured?.Message) ?? options.WhatsAppMessage ?? string.Empty;
        var showWhatsApp = enabled && number.Length is >= 8 and <= 15 && number.All(char.IsAsciiDigit) && !string.IsNullOrWhiteSpace(message);
        var contactHref = routes.PathFor(LeadPages.Contact, lang) ?? path;
        var origin = SitePaths.Absolute(site.Value.PublicBaseUrl, string.Empty);
        if (origin.Length == 0)
        {
            origin = $"{Request.Scheme}://{Request.Host}";
        }

        // The consent choice is per visitor and lives in the markup, so no shared cache may serve one visitor's page to another.
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.Vary = "Cookie";
        ViewData["Nav"] = "portfolio";
        ViewData["PageClass"] = "portfolio-main";
        // Standalone campaign page: no site navigation, footer or chat launcher (it mirrors the portfolio PDF).
        ViewData["HideChrome"] = true;

        return View("~/Views/Portfolio/Index.cshtml", new PortfolioPageModel(
            CtaHref: showWhatsApp
                ? "https://wa.me/" + number + "?text=" + Uri.EscapeDataString(message)
                : contactHref,
            WhatsAppNumber: showWhatsApp ? number : string.Empty,
            WhatsAppMessage: showWhatsApp ? message : string.Empty,
            ShowWhatsApp: showWhatsApp,
            SiteHome: origin + "/",
            ConsentAnalytics: ConsentValue(consent.AnalyticsAllowed),
            ConsentMarketing: ConsentValue(consent.MarketingAllowed)));
    }

    private string ConsentValue(bool allowed) => consent.HasDecision ? (allowed ? "granted" : "denied") : "unknown";
}
