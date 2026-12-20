namespace Genocs.Common.DataProtection;

/// <summary>
/// Well-known regulation identifiers used by <see cref="DataClassificationAttribute"/>.
/// </summary>
public static class Regulations
{
    /// <summary>
    /// General Data Protection Regulation.
    /// </summary>
    public const string Gdpr = "gdpr";

    /// <summary>
    /// Payment Card Industry Data Security Standard.
    /// </summary>
    public const string PciDss = "pci-dss";

    /// <summary>
    /// California Consumer Privacy Act.
    /// </summary>
    public const string Ccpa = "ccpa";
}
