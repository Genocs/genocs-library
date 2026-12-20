using Genocs.Logging.Configurations;
using Serilog.Core;
using Serilog.Events;

namespace Genocs.Logging.DataProtection;

/// <summary>
/// Redacts classified object members when Serilog destructures a logged value.
/// </summary>
internal sealed class DataClassificationDestructuringPolicy : IDestructuringPolicy
{
    private readonly DataProtectionOptions _options;

    public DataClassificationDestructuringPolicy(DataProtectionOptions? options = null)
        => _options = DataProtectionRedactor.Normalize(options);

    /// <inheritdoc />
    public bool TryDestructure(object value, ILogEventPropertyValueFactory propertyValueFactory, out LogEventPropertyValue result)
    {
        result = null!;
        if (!_options.Enabled || value is null)
        {
            return false;
        }

        Type type = value.GetType();
        if (!DataProtectionRedactor.HasClassifiedMembers(type))
        {
            return false;
        }

        var properties = new List<LogEventProperty>();
        foreach (DataProtectionRedactor.MemberClassification member in DataProtectionRedactor.GetMembers(type))
        {
            object? memberValue = DataProtectionRedactor.GetMemberValue(member, value);
            object? redacted = member.Action == DataProtectionAction.None
                ? memberValue
                : DataProtectionRedactor.Apply(memberValue, member.Action, _options);

            properties.Add(new LogEventProperty(member.Name, propertyValueFactory.CreatePropertyValue(redacted, destructureObjects: true)));
        }

        result = new StructureValue(properties, type.Name);
        return true;
    }
}
