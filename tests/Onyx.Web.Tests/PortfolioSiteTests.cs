using System.Net;
using System.Text.Json;
using System.Xml.Linq;
using Onyx.Contracts.Content;
using Onyx.Contracts.SiteContent;
using Onyx.Web.Content.SiteContent;
using Onyx.Web.Tests.Infrastructure;

namespace Onyx.Web.Tests;

/// <summary>
/// The creative portfolio page (<c>/ar/الأعمال-الإبداعية</c>, with the short campaign route <c>/portfolio</c>): rendered inside the
/// site layout, with its own CSP allowances, a consent-derived tracking state, and the WhatsApp switch turned off.
/// </summary>
public sealed class PortfolioSiteTests : IAsyncLifetime
{
    private const string ArabicPath = "/ar/%D8%A7%D9%84%D8%A3%D8%B9%D9%85%D8%A7%D9%84-%D8%A7%D9%84%D8%A5%D8%A8%D8%AF%D8%A7%D8%B9%D9%8A%D8%A9";
    private const string ContactPath = "%D8%AA%D9%88%D8%A7%D8%B5%D9%84-%D9%85%D8%B9%D9%86%D8%A7";

    private readonly OnyxWebFactory _factory = new();
    private HttpClient _browser = null!;

    public ValueTask InitializeAsync()
    {
        // The owner switch is on in appsettings.json; these tests cover the page with it off (the code default).
        _factory.Settings["Portfolio:ShowWhatsApp"] = "false";
        _browser = _factory.CreateBrowser();
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        _browser.Dispose();
        return _factory.DisposeAsync();
    }

    [Fact]
    public async Task Campaign_url_points_at_the_localized_page()
    {
        using var response = await _browser.GetPathAsync("/portfolio");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(ArabicPath, response.Location());
    }

    [Fact]
    public async Task Trailing_slash_on_the_page_relocates_permanently()
    {
        using var response = await _browser.GetPathAsync(ArabicPath + "/");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(ArabicPath, response.Location());
    }

    [Fact]
    public async Task Page_is_arabic_only_and_self_canonical()
    {
        var html = await _browser.GetHtmlAsync(ArabicPath);

        Assert.Contains("<html lang=\"ar\" dir=\"rtl\">", html, StringComparison.Ordinal);
        Assert.Contains($"<link rel=\"canonical\" href=\"{OnyxWebFactory.PublicBaseUrl}{ArabicPath}\">", html, StringComparison.Ordinal);
        Assert.Contains($"hreflang=\"ar\" href=\"{OnyxWebFactory.PublicBaseUrl}{ArabicPath}\"", html, StringComparison.Ordinal);
        Assert.Contains("hreflang=\"x-default\"", html, StringComparison.Ordinal);
        // English must not declare an alternate that would serve Arabic text under an English URL (the language switcher still
        // offers the English homepage, which is not an alternate of this page).
        Assert.DoesNotContain("rel=\"alternate\" hreflang=\"en\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Page_is_standalone_without_the_site_navigation_footer_or_chat_launcher()
    {
        var html = await _browser.GetHtmlAsync(ArabicPath);

        // Standalone campaign page, like the portfolio PDF: no site header/menu, footer or chat bubble.
        Assert.DoesNotContain("class=\"site-header", html, StringComparison.Ordinal);
        Assert.DoesNotContain("class=\"site-footer", html, StringComparison.Ordinal);
        Assert.DoesNotContain("class=\"support-chat\"", html, StringComparison.Ordinal);
        Assert.Contains("/css/site.css", html, StringComparison.Ordinal);
        Assert.Contains("/onyx-portfolio/css/onyx-portfolio.css", html, StringComparison.Ordinal);
        // Built from the site's own components, not a separate page design.
        Assert.Contains("class=\"page-hero page-hero--service", html, StringComparison.Ordinal);
        Assert.Contains("class=\"block__title\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"button button--primary button--arrow\"", html, StringComparison.Ordinal);
        // One document, one main landmark, and the site's own fonts instead of a second copy.
        Assert.Equal(1, CountOf(html, "<html"));
        Assert.Equal(1, CountOf(html, "<main"));
        Assert.DoesNotContain("IBMPlexSansArabic", html, StringComparison.Ordinal);
        Assert.Contains("<title>الأعمال الإبداعية: إنتاج الفيديو والتصوير والتصميم | ", html, StringComparison.Ordinal);
        Assert.Contains("\"@type\":\"BreadcrumbList\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task No_english_suggestion_is_offered_for_a_page_that_has_no_english_version()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(ArabicPath, UriKind.Relative));
        request.Headers.AcceptLanguage.Add(new System.Net.Http.Headers.StringWithQualityHeaderValue("en"));

        using var response = await _browser.SendAsync(request, TestContext.Current.CancellationToken);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("class=\"lang-suggest\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Contact_ctas_open_in_place_and_no_email_is_shown_without_one_in_site_settings()
    {
        var html = await _browser.GetHtmlAsync(ArabicPath);

        Assert.DoesNotContain("mailto:", html, StringComparison.Ordinal);
        Assert.DoesNotContain($"{ContactPath}\" target=", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Arabic_sitemap_lists_the_page_and_the_english_one_does_not()
    {
        _factory.Api.On(HttpMethod.Get, "api/v1/content/sitemap", _ => FakeOnyxApi.Json(new List<SitemapEntryResponse>()));
        _factory.Api.On(HttpMethod.Get, "api/v1/news/sitemap", _ => FakeOnyxApi.Json(new List<SitemapEntryResponse>()));

        var arabic = await LocationsAsync("/sitemaps/ar.xml");
        var english = await LocationsAsync("/sitemaps/en.xml");

        Assert.Contains(OnyxWebFactory.PublicBaseUrl + ArabicPath, arabic);
        Assert.DoesNotContain(english, location => location.Contains("%D8%A7%D9%84%D8%A3%D8%B9%D9%85%D8%A7%D9%84", StringComparison.Ordinal));
    }

    private async Task<List<string>> LocationsAsync(string path)
    {
        using var response = await _browser.GetPathAsync(path);
        var xml = XDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return xml.Descendants().Where(element => element.Name.LocalName == "loc").Select(element => element.Value).ToList();
    }

    private static int CountOf(string text, string value)
    {
        var count = 0;
        for (var index = text.IndexOf(value, StringComparison.Ordinal); index >= 0; index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    [Fact]
    public async Task Page_is_not_indexable_until_launch()
    {
        var html = await _browser.GetHtmlAsync(ArabicPath);

        Assert.Contains("<meta name=\"robots\" content=\"noindex, nofollow\">", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Page_widens_its_csp_only_for_what_it_uses()
    {
        using var response = await _browser.GetPathAsync(ArabicPath);
        var csp = response.Headers.GetValues("Content-Security-Policy").Single();

        Assert.Contains("frame-src 'self' https://drive.google.com", csp, StringComparison.Ordinal);
        Assert.Contains("style-src 'self' 'unsafe-inline'", csp, StringComparison.Ordinal);
        // Script policy is untouched: self-hosted with a nonce, and nothing else.
        var scripts = csp.Split(';').Single(directive => directive.TrimStart().StartsWith("script-src", StringComparison.Ordinal));
        Assert.Contains("'nonce-", scripts, StringComparison.Ordinal);
        Assert.DoesNotContain("unsafe-inline", scripts, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Missing_consent_is_never_treated_as_granted_and_the_page_is_not_cacheable()
    {
        using var response = await _browser.GetPathAsync(ArabicPath);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Contains("data-consent-analytics=\"unknown\"", html, StringComparison.Ordinal);
        Assert.Contains("data-consent-marketing=\"unknown\"", html, StringComparison.Ordinal);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task WhatsApp_ctas_stay_off_when_the_owner_switch_is_off()
    {
        var html = await _browser.GetHtmlAsync(ArabicPath);

        Assert.Contains("onx-pf no-wa", html, StringComparison.Ordinal);
        Assert.DoesNotContain("wa.me", html, StringComparison.Ordinal);
        // The calls to action still lead somewhere real: the site's Arabic contact page.
        Assert.Contains(ContactPath, html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Home_and_navigation_link_to_the_page_in_arabic_only()
    {
        var arabic = await _browser.GetHtmlAsync("/ar/");
        Assert.Contains(ArabicPath, arabic, StringComparison.Ordinal);

        var english = await _browser.GetHtmlAsync("/en/");
        Assert.DoesNotContain(ArabicPath, english, StringComparison.Ordinal);
    }
}

/// <summary>The WhatsApp channel on the portfolio page is an owner switch (<c>Portfolio:ShowWhatsApp</c>).</summary>
public sealed class PortfolioWhatsAppTests : IAsyncLifetime
{
    private const string ArabicPath = "/ar/%D8%A7%D9%84%D8%A3%D8%B9%D9%85%D8%A7%D9%84-%D8%A7%D9%84%D8%A5%D8%A8%D8%AF%D8%A7%D8%B9%D9%8A%D8%A9";

    private readonly OnyxWebFactory _factory = new();
    private HttpClient _browser = null!;

    public ValueTask InitializeAsync()
    {
        _factory.Settings["Portfolio:ShowWhatsApp"] = "true";
        _factory.Settings["Portfolio:WhatsAppNumber"] = "966504145417";
        _factory.Settings["Portfolio:WhatsAppMessage"] = "مرحباً، أود الاستفسار عن أعمالكم.";
        _browser = _factory.CreateBrowser();
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        _browser.Dispose();
        return _factory.DisposeAsync();
    }

    [Fact]
    public async Task Every_cta_uses_the_configured_number()
    {
        var html = await _browser.GetHtmlAsync(ArabicPath);

        Assert.DoesNotContain("no-wa", html, StringComparison.Ordinal);
        Assert.Contains("wa.me/966504145417", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Shared_urls_are_absolute_and_the_number_is_displayed_once()
    {
        var html = await _browser.GetHtmlAsync(ArabicPath);

        Assert.Contains($"<link rel=\"canonical\" href=\"{OnyxWebFactory.PublicBaseUrl}{ArabicPath}\">", html, StringComparison.Ordinal);
        Assert.Contains($"{OnyxWebFactory.PublicBaseUrl}/onyx-portfolio/img/og-portfolio.jpg", html, StringComparison.Ordinal);
        Assert.Contains("966 50 414 5417", html, StringComparison.Ordinal);
        Assert.Contains("data-wa-number=\"966504145417\"", html, StringComparison.Ordinal);
        Assert.Contains("class=\"wa-float\"", html, StringComparison.Ordinal);
    }
}

/// <summary>The WhatsApp button on the portfolio page is controlled from Admin → Website settings.</summary>
public sealed class PortfolioWhatsAppAdminControlTests : IAsyncLifetime
{
    private const string ArabicPath = "/ar/%D8%A7%D9%84%D8%A3%D8%B9%D9%85%D8%A7%D9%84-%D8%A7%D9%84%D8%A5%D8%A8%D8%AF%D8%A7%D8%B9%D9%8A%D8%A9";

    private readonly OnyxWebFactory _factory = new();
    private HttpClient _browser = null!;

    public ValueTask InitializeAsync()
    {
        _browser = _factory.CreateBrowser();
        return ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        _browser.Dispose();
        return _factory.DisposeAsync();
    }

    [Fact]
    public async Task Published_settings_enable_the_button_with_the_admin_number_and_message()
    {
        PublishSettings(new SiteSettingsContent
        {
            PortfolioWhatsApp = new SiteWhatsAppChannel
            {
                Enabled = true,
                Number = "966500000001",
                Message = new Dictionary<string, string> { ["ar"] = "مرحباً، أود الاستفسار عن أعمالكم." },
            },
        });

        var html = await _browser.GetHtmlAsync(ArabicPath);

        Assert.DoesNotContain("no-wa", html, StringComparison.Ordinal);
        Assert.Contains("wa.me/966500000001", html, StringComparison.Ordinal);
        Assert.Contains("class=\"wa-float\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Published_settings_turn_the_button_off_even_when_the_code_option_is_on()
    {
        _factory.Settings["Portfolio:ShowWhatsApp"] = "true";
        _factory.Settings["Portfolio:WhatsAppNumber"] = "966504145417";
        _factory.Settings["Portfolio:WhatsAppMessage"] = "مرحباً، أود الاستفسار عن أعمالكم.";
        PublishSettings(new SiteSettingsContent { PortfolioWhatsApp = new SiteWhatsAppChannel { Enabled = false } });

        var html = await _browser.GetHtmlAsync(ArabicPath);

        Assert.Contains("onx-pf no-wa", html, StringComparison.Ordinal);
        Assert.DoesNotContain("wa.me", html, StringComparison.Ordinal);
        Assert.DoesNotContain("class=\"wa-float\"", html, StringComparison.Ordinal);
    }

    private void PublishSettings(SiteSettingsContent settings) =>
        _factory.Api.On(HttpMethod.Get, "api/v1/site-content", _ => FakeOnyxApi.Json(new PublicSiteContentResponse(new Dictionary<string, string>
        {
            [SiteContentKeys.Settings] = JsonSerializer.Serialize(settings, SiteContentSnapshot.Json),
        })));
}
