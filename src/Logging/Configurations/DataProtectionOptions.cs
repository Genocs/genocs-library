namespace Genocs.Logging.Configurations;

/// <summary>
/// Controls skip, mask, and hash handling for classified log values.
/// </summary>
public class DataProtectionOptions
{
    /// <summary>
    /// Enables data protection redaction. Default is <c>true</c>.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Placeholder written when a value is skipped.
    /// </summary>
    public string SkipPlaceholder { get; set; } = "[SKIPPED]";

    /// <summary>
    /// Character used when masking a value.
    /// </summary>
    public char MaskCharacter { get; set; } = '*';

    /// <summary>
    /// Number of trailing characters left visible by <c>mask-last4</c>.
    /// </summary>
    public int VisibleSuffixLength { get; set; } = 4;

    /// <summary>
    /// JSON property names that are skipped in captured HTTP payloads.
    /// </summary>
    public ICollection<string> SkipPropertyNames { get; set; } =
    [
        "password",
        "secret",
        "token",
        "email",
        "iban"
    ];

    /// <summary>
    /// JSON property names that are masked in captured HTTP payloads.
    /// </summary>
    public ICollection<string> MaskPropertyNames { get; set; } =
    [
        "cardNumber",
        "card_number",
        "pan"
    ];
}
