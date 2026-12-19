namespace Onyx.Contracts.SiteContent;

/// <summary>
/// The WhatsApp contact channel on the creative portfolio page, controlled from Admin → Website settings.
/// <see cref="Enabled"/> null means an editor has not saved this section (the code-owned option applies); false hides
/// WhatsApp; true shows the floating button and the WhatsApp calls to action.
/// </summary>
public sealed record SiteWhatsAppChannel
{
    public bool? Enabled { get; init; }

    /// <summary>International format, digits only (8–15 digits, no <c>+</c>, no spaces).</summary>
    public string? Number { get; init; }

    /// <summary>Pre-filled WhatsApp message: language code → text.</summary>
    public IReadOnlyDictionary<string, string> Message { get; init; } = new Dictionary<string, string>();
}
