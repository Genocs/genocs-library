namespace Genocs.Common.DataProtection;

/// <summary>
/// Marks a property as carrying classified data.
/// </summary>
/// <remarks>
/// The attribute is independent of OpenAPI and can later drive runtime handling such as log redaction.
/// For positional records, apply it as <c>[property: DataClassification(DataClassification.Pii)]</c>.
/// </remarks>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public sealed class DataClassificationAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DataClassificationAttribute"/> class.
    /// </summary>
    /// <param name="classification">The classification of the annotated member.</param>
    public DataClassificationAttribute(DataClassification classification)
        => Classification = classification;

    /// <summary>
    /// Gets the classification of the annotated member.
    /// </summary>
    public DataClassification Classification { get; }

    /// <summary>
    /// Gets the applicable regulations, for example <see cref="Regulations.Gdpr"/>.
    /// </summary>
    public string[] Regulations { get; init; } = [];

    /// <summary>
    /// Gets the optional sensitivity level.
    /// </summary>
    /// <remarks>Suggested values are <c>low</c>, <c>high</c>, and <c>critical</c>.</remarks>
    public string? Sensitivity { get; init; }

    /// <summary>
    /// Gets the optional handling hint.
    /// </summary>
    /// <remarks>Suggested values include <c>never-log</c>, <c>mask-last4</c>, and <c>hash</c>.</remarks>
    public string? Handling { get; init; }
}
