using System.Reflection;
using Genocs.Common.DataProtection;
using Swashbuckle.AspNetCore.SwaggerGen;

#if NET10_0_OR_GREATER
using System.Text.Json.Nodes;
using Microsoft.OpenApi;
#else
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
#endif

namespace Genocs.WebApi.OpenApi.Filters;

/// <summary>
/// Adds <c>x-data-classification</c> extensions to property schemas annotated with <see cref="DataClassificationAttribute"/>.
/// </summary>
public sealed class DataClassificationSchemaFilter : ISchemaFilter
{
    /// <summary>
    /// OpenAPI extension key for the data classification value.
    /// </summary>
    public const string ClassificationKey = "x-data-classification";

    /// <summary>
    /// OpenAPI extension key for applicable regulations.
    /// </summary>
    public const string RegulationsKey = "x-regulations";

    /// <summary>
    /// OpenAPI extension key for the sensitivity level.
    /// </summary>
    public const string SensitivityKey = "x-sensitivity";

    /// <summary>
    /// OpenAPI extension key for the handling hint.
    /// </summary>
    public const string HandlingKey = "x-handling";

#if NET10_0_OR_GREATER
    /// <inheritdoc />
    public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
    {
        DataClassificationAttribute? attribute = GetAttribute(context);
        if (attribute is null || schema is not OpenApiSchema target)
        {
            return;
        }

        target.Extensions ??= new Dictionary<string, IOpenApiExtension>();
        target.Extensions[ClassificationKey] = CreateExtension(ToKebab(attribute.Classification));

        if (attribute.Regulations.Length > 0)
        {
            JsonArray regulations = [];
            foreach (string regulation in attribute.Regulations)
            {
                regulations.Add(regulation);
            }

            target.Extensions[RegulationsKey] = new JsonNodeExtension(regulations);
        }

        if (attribute.Sensitivity is not null)
        {
            target.Extensions[SensitivityKey] = CreateExtension(attribute.Sensitivity);
        }

        if (attribute.Handling is not null)
        {
            target.Extensions[HandlingKey] = CreateExtension(attribute.Handling);
        }
    }

    private static JsonNodeExtension CreateExtension(string value)
        => new(JsonValue.Create(value) ?? JsonValue.Create(string.Empty)!);
#else
    /// <inheritdoc />
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        DataClassificationAttribute? attribute = GetAttribute(context);
        if (attribute is null)
        {
            return;
        }

        schema.Extensions[ClassificationKey] = new OpenApiString(ToKebab(attribute.Classification));

        if (attribute.Regulations.Length > 0)
        {
            OpenApiArray regulations = [];
            foreach (string regulation in attribute.Regulations)
            {
                regulations.Add(new OpenApiString(regulation));
            }

            schema.Extensions[RegulationsKey] = regulations;
        }

        if (attribute.Sensitivity is not null)
        {
            schema.Extensions[SensitivityKey] = new OpenApiString(attribute.Sensitivity);
        }

        if (attribute.Handling is not null)
        {
            schema.Extensions[HandlingKey] = new OpenApiString(attribute.Handling);
        }
    }
#endif

    private static DataClassificationAttribute? GetAttribute(SchemaFilterContext context)
        => context.MemberInfo?.GetCustomAttribute<DataClassificationAttribute>(inherit: true);

    private static string ToKebab(DataClassification classification) => classification switch
    {
        DataClassification.SpecialCategory => "special-category",
        _ => classification.ToString().ToLowerInvariant()
    };
}
