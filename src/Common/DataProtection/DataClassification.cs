namespace Genocs.Common.DataProtection;

/// <summary>
/// Classification of a data element.
/// </summary>
public enum DataClassification
{
    /// <summary>
    /// Data intended for public access.
    /// </summary>
    Public,

    /// <summary>
    /// Data intended for internal use only.
    /// </summary>
    Internal,

    /// <summary>
    /// Personally identifiable information.
    /// </summary>
    Pii,

    /// <summary>
    /// Special category personal data.
    /// </summary>
    SpecialCategory,

    /// <summary>
    /// Payment card data subject to PCI DSS.
    /// </summary>
    Pci
}
