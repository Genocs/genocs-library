using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Genocs.Common.DataProtection;
using Genocs.Logging.Configurations;

namespace Genocs.Logging.DataProtection;

/// <summary>
/// Applies skip, mask, and hash handling to classified values.
/// </summary>
internal static class DataProtectionRedactor
{
    private static readonly ConcurrentDictionary<Type, MemberClassification[]> MemberCache = new();

    public static DataProtectionOptions Normalize(DataProtectionOptions? options)
    {
        DataProtectionOptions source = options ?? new DataProtectionOptions();
        return new DataProtectionOptions
        {
            Enabled = source.Enabled,
            SkipPlaceholder = string.IsNullOrWhiteSpace(source.SkipPlaceholder) ? "[SKIPPED]" : source.SkipPlaceholder,
            MaskCharacter = source.MaskCharacter == default ? '*' : source.MaskCharacter,
            VisibleSuffixLength = source.VisibleSuffixLength <= 0 ? 4 : source.VisibleSuffixLength,
            SkipPropertyNames = NormalizeNames(source.SkipPropertyNames, ["password", "secret", "token", "email", "iban"]),
            MaskPropertyNames = NormalizeNames(source.MaskPropertyNames, ["cardNumber", "card_number", "pan"])
        };
    }

    public static bool HasClassifiedMembers(Type type)
        => GetMembers(type).Any(member => member.Action != DataProtectionAction.None);

    public static DataProtectionAction ResolveAction(DataClassificationAttribute? attribute)
    {
        if (attribute is null)
        {
            return DataProtectionAction.None;
        }

        if (!string.IsNullOrWhiteSpace(attribute.Handling))
        {
            if (attribute.Handling.Equals("never-log", StringComparison.OrdinalIgnoreCase))
            {
                return DataProtectionAction.Skip;
            }

            if (attribute.Handling.Equals("mask-last4", StringComparison.OrdinalIgnoreCase))
            {
                return DataProtectionAction.Mask;
            }

            if (attribute.Handling.Equals("hash", StringComparison.OrdinalIgnoreCase))
            {
                return DataProtectionAction.Hash;
            }
        }

        return attribute.Classification is DataClassification.Pii or DataClassification.SpecialCategory or DataClassification.Pci
            ? DataProtectionAction.Skip
            : DataProtectionAction.None;
    }

    public static DataProtectionAction ResolveJsonPropertyAction(string propertyName, DataProtectionOptions options)
    {
        if (options.SkipPropertyNames.Contains(propertyName, StringComparer.OrdinalIgnoreCase))
        {
            return DataProtectionAction.Skip;
        }

        if (options.MaskPropertyNames.Contains(propertyName, StringComparer.OrdinalIgnoreCase))
        {
            return DataProtectionAction.Mask;
        }

        return DataProtectionAction.None;
    }

    public static object? Apply(object? value, DataProtectionAction action, DataProtectionOptions options)
    {
        if (action == DataProtectionAction.None)
        {
            return value;
        }

        if (action == DataProtectionAction.Skip || value is null)
        {
            return options.SkipPlaceholder;
        }

        string text = Convert.ToString(value) ?? string.Empty;
        return action == DataProtectionAction.Mask
            ? Mask(text, options)
            : Hash(text);
    }

    public static object RedactObject(object value, DataProtectionOptions options)
    {
        if (!options.Enabled)
        {
            return value;
        }

        return RedactValue(value, options) ?? options.SkipPlaceholder;
    }

    public static MemberClassification[] GetMembers(Type type)
        => MemberCache.GetOrAdd(type, static currentType =>
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public;
            IEnumerable<MemberClassification> properties = currentType
                .GetProperties(flags)
                .Where(property => property.GetIndexParameters().Length == 0 && property.CanRead)
                .Select(property => new MemberClassification(
                    property.Name,
                    property,
                    ResolveAction(property.GetCustomAttribute<DataClassificationAttribute>(inherit: true))));

            IEnumerable<MemberClassification> fields = currentType
                .GetFields(flags)
                .Select(field => new MemberClassification(
                    field.Name,
                    field,
                    ResolveAction(field.GetCustomAttribute<DataClassificationAttribute>(inherit: true))));

            return [.. properties, .. fields];
        });

    public static object? GetMemberValue(MemberClassification member, object instance)
        => member.Member switch
        {
            PropertyInfo property => property.GetValue(instance),
            FieldInfo field => field.GetValue(instance),
            _ => null
        };

    private static object? RedactValue(object? value, DataProtectionOptions options)
    {
        if (value is null || IsScalar(value.GetType()))
        {
            return value;
        }

        if (value is IDictionary dictionary)
        {
            var redacted = new Dictionary<string, object?>();
            foreach (DictionaryEntry entry in dictionary)
            {
                string key = Convert.ToString(entry.Key) ?? string.Empty;
                DataProtectionAction action = ResolveJsonPropertyAction(key, options);
                redacted[key] = action == DataProtectionAction.None
                    ? RedactValue(entry.Value, options)
                    : Apply(entry.Value, action, options);
            }

            return redacted;
        }

        if (value is IEnumerable enumerable and not string)
        {
            return enumerable.Cast<object?>().Select(item => RedactValue(item, options)).ToList();
        }

        MemberClassification[] members = GetMembers(value.GetType());
        if (members.Length == 0)
        {
            return value;
        }

        var result = new Dictionary<string, object?>();
        foreach (MemberClassification member in members)
        {
            object? memberValue = GetMemberValue(member, value);
            result[member.Name] = member.Action == DataProtectionAction.None
                ? RedactValue(memberValue, options)
                : Apply(memberValue, member.Action, options);
        }

        return result;
    }

    private static string Mask(string value, DataProtectionOptions options)
    {
        if (string.IsNullOrEmpty(value))
        {
            return options.SkipPlaceholder;
        }

        int visible = Math.Min(options.VisibleSuffixLength, value.Length);
        int maskedLength = Math.Max(value.Length - visible, 0);
        return new string(options.MaskCharacter, maskedLength) + value[^visible..];
    }

    private static string Hash(string value)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(hash)[..16].ToLowerInvariant();
    }

    private static bool IsScalar(Type type)
    {
        Type underlying = Nullable.GetUnderlyingType(type) ?? type;
        return underlying.IsPrimitive
               || underlying.IsEnum
               || underlying == typeof(string)
               || underlying == typeof(decimal)
               || underlying == typeof(DateTime)
               || underlying == typeof(DateTimeOffset)
               || underlying == typeof(Guid)
               || underlying == typeof(TimeSpan);
    }

    private static string[] NormalizeNames(ICollection<string>? names, string[] fallback)
    {
        string[] source = names is { Count: > 0 } ? [.. names] : fallback;
        return source
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    internal readonly record struct MemberClassification(string Name, MemberInfo Member, DataProtectionAction Action);
}
