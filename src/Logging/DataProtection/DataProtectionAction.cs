namespace Genocs.Logging.DataProtection;

/// <summary>
/// Redaction action applied to a classified value.
/// </summary>
internal enum DataProtectionAction
{
    /// <summary>
    /// Leave the value unchanged.
    /// </summary>
    None,

    /// <summary>
    /// Replace the value with a skip placeholder.
    /// </summary>
    Skip,

    /// <summary>
    /// Mask all but the configured suffix.
    /// </summary>
    Mask,

    /// <summary>
    /// Replace the value with a truncated hash.
    /// </summary>
    Hash
}
